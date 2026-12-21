using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 나무의 겉모습 연출만 맡는다. 체력·판정 같은 로직은 Trees가 맡는다.
// 모델을 VARCO 모델로 바꾸거나 애니메이션을 넣을 때는 이 클래스만 고치면 된다.
public class TreeView : MonoBehaviour
{
    // 정화 셰이더의 맞은 번쩍임 값(rgb 색, a 세기). 보라·안개를 다 칠한 뒤 덮는다.
    private static readonly int HIT_FLASH_ID = Shader.PropertyToID("_HitFlash");

    [Tooltip("모델이 들어 있는 자식. 흔들림 연출이 이 위치를 움직인다. 모델을 바꿀 때는 이 아래만 교체한다.")]
    [SerializeField] private Transform _visual;
    [SerializeField] private TreeHpBar _hpBar;

    [Header("피격 연출")]
    [SerializeField] private float _hitShakeDuration = 0.15f;
    [SerializeField] private float _hitShakeStrength = 0.16f;
    [Tooltip("맞는 순간 덮는 색. 범위 공격으로 몇 그루가 맞았는지 보이게 한다.")]
    [SerializeField] private Color _hitFlashColor = new(1f, 0.86f, 0.62f);
    [Tooltip("맞는 순간 번쩍임 세기(0~1). 1이면 나무가 완전히 그 색이 된다.")]
    [SerializeField, Range(0f, 1f)] private float _hitFlashStrength = 0.3f;
    [Tooltip("번쩍임이 원래 색으로 돌아오는 시간(초)")]
    [SerializeField, Min(0f)] private float _hitFlashDuration = 0.15f;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _tintBlock;
    private Vector3 _visualBasePosition;
    private CancellationTokenSource _hitCts;
    private bool _isInitialized;

    private void OnDisable()
    {
        CancelHit();
    }

    // 풀에서 꺼낼 때마다 처음 모습으로 되돌린다.
    public void ResetView()
    {
        Initialize();
        CancelHit();
        _visual.localPosition = _visualBasePosition;
        ClearTint();
        _hpBar.Hide();
    }

    public void PlayHit(float _hpRatio)
    {
        Initialize();
        // 체력바는 띄우지 않는다(나무 위 숫자·막대 없이 흔들림으로만 알린다).

        // 연달아 맞으면 앞 흔들림을 끊고 새로 흔든다.
        CancelHit();
        _hitCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        PlayHitAsync(_hitCts.Token).Forget();
    }

    // 프리팹이 꺼진 채로 만들어질 수 있으므로 Awake 대신 처음 쓸 때 준비한다.
    private void Initialize()
    {
        if (_isInitialized)
        {
            return;
        }

        // 모델은 여러 메시로 이뤄질 수 있으므로 자식 렌더러를 모두 물들인다.
        _renderers = _visual.GetComponentsInChildren<Renderer>();
        _tintBlock = new MaterialPropertyBlock();
        _visualBasePosition = _visual.localPosition;
        _isInitialized = true;
    }

    private async UniTaskVoid PlayHitAsync(CancellationToken _token)
    {
        SetFlash(TreeHitFlash.Amount(0f, _hitFlashDuration, _hitFlashStrength));

        try
        {
            float _elapsed = 0f;
            float _length = Mathf.Max(_hitShakeDuration, _hitFlashDuration);
            while (_elapsed < _length)
            {
                // 바닥과 나란하게(XZ) 흔든다. 흔들림이 끝나도 번쩍임은 끝까지 빠진다.
                if (_elapsed < _hitShakeDuration)
                {
                    Vector2 _offset = UnityEngine.Random.insideUnitCircle * _hitShakeStrength;
                    _visual.localPosition = _visualBasePosition + new Vector3(_offset.x, 0f, _offset.y);
                }
                else
                {
                    _visual.localPosition = _visualBasePosition;
                }

                SetFlash(TreeHitFlash.Amount(_elapsed, _hitFlashDuration, _hitFlashStrength));
                await UniTask.Yield(PlayerLoopTiming.Update, _token);
                _elapsed += Time.deltaTime;
            }

            _visual.localPosition = _visualBasePosition;
            ClearTint();
        }
        catch (OperationCanceledException)
        {
            // 다음 타격이나 풀로 돌아가기가 연출을 이어받는다.
        }
    }

    private void CancelHit()
    {
        if (_hitCts == null)
        {
            return;
        }

        _hitCts.Cancel();
        _hitCts.Dispose();
        _hitCts = null;
    }

    // 머티리얼을 복제하지 않고 맞은 번쩍임만 덮어쓴다. 나무 수백 그루가 머티리얼을 공유하기 때문이다.
    private void SetFlash(float _amount)
    {
        _tintBlock.Clear();
        _tintBlock.SetColor(HIT_FLASH_ID, new Color(_hitFlashColor.r, _hitFlashColor.g, _hitFlashColor.b, _amount));
        foreach (Renderer _target in _renderers)
        {
            _target.SetPropertyBlock(_tintBlock);
        }
    }

    // 덮어쓴 색을 지워 머티리얼 원래 색으로 돌린다.
    private void ClearTint()
    {
        foreach (Renderer _target in _renderers)
        {
            _target.SetPropertyBlock(null);
        }
    }
}
