using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using Unity.Netcode;
using UnityEngine;

// 협동 플레이어 애니메이션만 맡는다. 이동·공격 로직은 모르고 결과(위치 변화, 휘두르기)만 받아 애니메이터에 넘긴다.
// - 몸(다른 사람에게 보이는 치비): 위치 변화로 대기·달리기를 섞고, 휘두르면 베기(Clip_Chop)를 튼다.
// - 1인칭 팔(내 화면에만 보이는 치비 팔과 도끼): 휘두르면 같은 베기를 튼다.
// 휘두르기는 주인이 _swingCount를 올려 알리고, 다른 컴퓨터는 값이 바뀔 때 베기를 튼다(중간 참가자는 지난 값을 무시).
public class CoopPlayerAnimator : NetworkBehaviour
{
    private static readonly int SPEED_ID = Animator.StringToHash("Speed");
    private static readonly int CHOP_STATE_ID = Animator.StringToHash("Chop");
    private static readonly int ATTACK_SPEED_ID = Animator.StringToHash("AttackSpeed");
    private const string ACTION_LAYER = "Action";
    private static readonly int PLANT_STATE_ID = Animator.StringToHash("Plant");
    private const string LOCOMOTION_LAYER = "Locomotion";
    private const float PLANT_FADE_SECONDS = 0.2f;
    // 도끼를 쥐는 레이어(오른팔·오른손가락). 도끼를 내려놓으면 꺼서 두 손을 자유롭게 한다.
    private static readonly string[] AXE_LAYERS = { "Carry", "Grip" };
    private const string BODY_AXE_SOCKET = "AxeSocket";

    [Tooltip("다른 사람에게 보이는 몸의 애니메이터(휴머노이드)")]
    [SerializeField] private Animator _bodyAnimator;
    [Tooltip("내 화면에만 보이는 1인칭 팔의 애니메이터(휴머노이드)")]
    [SerializeField] private Animator _armsAnimator;
    [Tooltip("베기 상태에 쓴 클립. 길이를 읽어 공격 속도에 맞게 재생 속도를 정한다.")]
    [SerializeField] private AnimationClip _chopClip;
    [Tooltip("빠르기를 부드럽게 따라가는 시간(초). 다른 사람 위치가 네트워크로 몰려 와도 대기·달리기가 깜빡이지 않게 한다.")]
    [SerializeField] private float _speedSmoothTime = 0.15f;
    [Tooltip("휘두를 때 베기로 넘어가는 시간(초). 길면 타격 순간이 늦게 보인다.")]
    [SerializeField] private float _chopFadeTime = 0.05f;

    [SerializeField] private CoopPlayer _player;
    [SerializeField] private FirstPersonAttack _attack;

    // 주인만 쓴다. 휘두를 때마다 1씩 올린다.
    private readonly NetworkVariable<int> _swingCount = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private readonly CompositeDisposable _spawnDisposables = new();
    private Vector3 _lastPosition;
    private float _smoothedSpeed;
    // 엔딩에서 걸어오는 빠르기(m/s). 0이면 평소처럼 이동 속도에 견준다.
    private float _walkPace;
    private CancellationTokenSource _hitStopCts;

    private void Awake()
    {
        _bodyAnimator.applyRootMotion = false;
        _armsAnimator.applyRootMotion = false;
        CharacterCulling.Assign(_bodyAnimator.transform);
    }

    public override void OnNetworkSpawn()
    {
        _lastPosition = transform.position;
        _smoothedSpeed = 0f;
        _bodyAnimator.SetFloat(SPEED_ID, 0f);
        _armsAnimator.SetFloat(SPEED_ID, 0f);
        SetWalkPace(0f);
        // 풀에서 다시 나온 플레이어가 엔딩 연출 중 내려놓은 도끼를 그대로 두지 않게.
        SetAxeHeld(true);

        if (IsOwner)
        {
            _attack.OnSwing.Subscribe(_ =>
            {
                EndHitStop();
                PlayChop(_armsAnimator);
                PlayChop(_bodyAnimator);
                _swingCount.Value++;
            }).AddTo(_spawnDisposables);
        }
        else
        {
            _swingCount.OnValueChanged += HandleSwingCountChanged;
        }

        // 대기 ↔ 달리기 섞기는 매 프레임 감쇠를 줘야 부드러우므로 프레임마다 값을 넘긴다.
        // 다른 사람은 NetworkTransform이 옮기므로 속도 대신 위치 변화로 구한다(모든 컴퓨터가 같은 식).
        Observable.EveryUpdate()
            .Subscribe(_ => UpdateSpeed())
            .AddTo(_spawnDisposables);
    }

    public override void OnNetworkDespawn()
    {
        EndHitStop();
        _swingCount.OnValueChanged -= HandleSwingCountChanged;
        _spawnDisposables.Clear();
    }

    public override void OnDestroy()
    {
        _spawnDisposables.Dispose();
        base.OnDestroy();
    }

    private void HandleSwingCountChanged(int _previous, int _current)
    {
        PlayChop(_bodyAnimator);
    }

    private void UpdateSpeed()
    {
        Vector3 _position = transform.position;
        _smoothedSpeed = PlayerAnimationMath.SmoothedSpeed(_smoothedSpeed, _position - _lastPosition, Time.deltaTime, _speedSmoothTime);
        _lastPosition = _position;
        if (_walkPace > 0f)
        {
            _bodyAnimator.SetFloat(SPEED_ID, PlayerAnimationMath.WalkRatio(_smoothedSpeed, _walkPace));
            _bodyAnimator.speed = PlayerAnimationMath.WalkPlayback(_smoothedSpeed, _walkPace);
            return;
        }

        _bodyAnimator.SetFloat(SPEED_ID, PlayerAnimationMath.SpeedRatio(_smoothedSpeed, _player.MoveSpeed));
    }

    /// <summary>엔딩 연출: 몸이 _pace(m/s)로 움직이면 걷기 동작을 튼다. 0이면 평소로. 모든 컴퓨터가 각자 부른다.</summary>
    public void SetWalkPace(float _pace)
    {
        _walkPace = _pace;
        _bodyAnimator.speed = 1f;
    }

    /// <summary>몸의 오른손(엔딩에서 도끼를 내려놓고 씨앗을 쥔다)</summary>
    public Transform BodyRightHand => _bodyAnimator.GetBoneTransform(HumanBodyBones.RightHand);

    /// <summary>몸 손의 도끼를 보이거나 숨긴다(엔딩에서 심는 사람은 도끼를 땅에 내려놓는다). 도끼를 쥐는 레이어도 같이 켜고 끈다.
    /// 모든 컴퓨터가 각자 부른다(보이는 것만 바꾼다).</summary>
    public void SetAxeHeld(bool _isHeld)
    {
        Transform _hand = BodyRightHand;
        Transform _socket = _hand != null ? _hand.Find(BODY_AXE_SOCKET) : null;
        if (_socket != null && _socket.TryGetComponent(out AxeSkinView _axe))
        {
            _axe.SetHeld(_isHeld);
        }

        foreach (string _layer in AXE_LAYERS)
        {
            int _index = _bodyAnimator.GetLayerIndex(_layer);
            if (_index >= 0)
            {
                _bodyAnimator.SetLayerWeight(_index, _isHeld ? 1f : 0f);
            }
        }
    }

    /// <summary>엔딩 연출: 몸이 쪼그려 앉아 씨앗을 심는다(Clip_Plant, 몸 전체 레이어). 모든 컴퓨터가 연출 시간표에 맞춰 각자 부른다.</summary>
    public void PlayPlantOnBody()
    {
        if (!_bodyAnimator.isActiveAndEnabled)
        {
            return;
        }

        _bodyAnimator.CrossFadeInFixedTime(PLANT_STATE_ID, PLANT_FADE_SECONDS, _bodyAnimator.GetLayerIndex(LOCOMOTION_LAYER), 0f);
    }

    /// <summary>도끼가 박힌 것처럼 1인칭 팔을 _seconds 동안 멈춘다(내 화면만). 다음 휘두르기가 시작되면 바로 풀린다.</summary>
    public void HitStop(float _seconds)
    {
        EndHitStop();
        if (_seconds <= 0f || !IsSpawned)
        {
            return;
        }

        _hitStopCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        HitStopAsync(_seconds, _hitStopCts.Token).Forget();
    }

    private async UniTaskVoid HitStopAsync(float _seconds, CancellationToken _token)
    {
        _armsAnimator.speed = 0f;
        bool _isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(_seconds), cancellationToken: _token).SuppressCancellationThrow();
        if (!_isCanceled)
        {
            _armsAnimator.speed = 1f;
        }
    }

    private void EndHitStop()
    {
        if (_hitStopCts == null)
        {
            return;
        }

        _hitStopCts.Cancel();
        _hitStopCts.Dispose();
        _hitStopCts = null;
        _armsAnimator.speed = 1f;
    }

    private void PlayChop(Animator _animator)
    {
        if (!_animator.isActiveAndEnabled)
        {
            return;
        }

        // 클립 한 번이 휘두르기 한 번(1 / 공격 속도) 안에 끝나도록 재생 속도를 맞춘다.
        _animator.SetFloat(ATTACK_SPEED_ID, PlayerAnimationMath.ChopPlaybackSpeed(_chopClip.length, _player.AttacksPerSecond));

        // 트리거·전환을 거치면 이전 베기가 끝나는 전환 동안 시작이 늦어져 타격 판정과 어긋난다.
        // 휘두를 때마다 베기를 처음부터 바로 시작해, 클립의 타격 프레임(50%)이 FirstPersonAttack의 타격 시점과 맞게 한다.
        _animator.CrossFadeInFixedTime(CHOP_STATE_ID, _chopFadeTime, _animator.GetLayerIndex(ACTION_LAYER), 0f);
    }
}
