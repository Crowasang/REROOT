using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer.Unity;
using Object = UnityEngine.Object;

// 통나무 빨려 들어오기(내 화면에서만). 내 가방 개수가 늘면, 근처에서 막 쓰러진 나무 자리에서 작은 통나무가
// 튀어 올라 카메라 아래 가장자리로 날아와 사라진다. 고르는 계산은 LogPullPlanner, 수치는 LogPullSettings.
// 황금 통나무(IGoldenLogs)는 금색으로 더 크고 천천히 날아온다.
// 네트워크로 주고받는 것은 없다: 숲 쓰러짐(IForest.OnTreeFelled)과 가방 개수(NetworkVariable)는 이미 모든 화면에 온다.
public sealed class LogPullPresenter : IStartable, IDisposable, IEffectWarmup
{
    private readonly IForest _forest;
    private readonly ILocalPlayer _localPlayer;
    private readonly LogPullSettings _settings;
    private readonly IAudioService _audio;
    private readonly IStatService _stats;
    private readonly IGoldenLogs _goldenLogs;
    private readonly GoldenLogSettings _goldenSettings;
    private readonly CompositeDisposable _disposables = new();
    private readonly List<Vector3> _starts = new();
    private readonly List<(Transform Log, Tween Tween, FlyingLogDrawer Drawer)> _flying = new();
    private readonly CancellationTokenSource _cts = new();

    private LogPullPlanner _planner;
    private ObjectPool<Transform> _pool;
    private GameObject _root;
    private FlyingLogDrawer _drawer;
    private FlyingLogDrawer _goldenDrawer;
    private CoopPlayer _me;
    private IDisposable _countSubscription;
    private int _lastCount;
    // 기다리는 동안 늘어난 목재를 모은다. 호스트는 나무마다 가방이 바로 바뀌어, 기다림은 하나만 둔다.
    private int _pendingGain;
    private bool _isPullPending;

    // 통나무가 튀어 나오는 높이(밑동에서, 몸통 쯤)
    private const float START_HEIGHT = 1f;
    // 날아가며 도는 최대 각속도(도/비행 한 번)
    private const float MAX_SPIN = 540f;

    public LogPullPresenter(IForest _forest, ILocalPlayer _localPlayer, LogPullSettings _settings, IAudioService _audio, IStatService _stats,
        IGoldenLogs _goldenLogs, GoldenLogSettings _goldenSettings)
    {
        this._forest = _forest;
        this._localPlayer = _localPlayer;
        this._settings = _settings;
        this._audio = _audio;
        this._stats = _stats;
        this._goldenLogs = _goldenLogs;
        this._goldenSettings = _goldenSettings;
    }

    public void Start()
    {
        _planner = new LogPullPlanner(_settings.MaxLogsPerPull, _settings.MaxRecorded, _settings.RecentSeconds,
            _settings.ExtraScalePerLog, _settings.MaxScale);
        _root = new GameObject("LogPull");
        _drawer = new FlyingLogDrawer(_settings.LogMesh, _settings.LogMaterial, 0, false);
        _goldenDrawer = new FlyingLogDrawer(_settings.LogMesh, _goldenSettings.LogMaterial, 0, false);
        _pool = new ObjectPool<Transform>(CreateLog, null, null, DestroyLog, false, 8, _settings.MaxFlying);
        _pool.Warm(_settings.MaxFlying);
        Observable.EveryUpdate(UnityFrameProvider.PreLateUpdate).Subscribe(_ => DrawFlying()).AddTo(_disposables);

        _forest.OnTreeFelled.Subscribe(RecordFelled).AddTo(_disposables);
        _localPlayer.Player.Subscribe(BindPlayer).AddTo(_disposables);
        _goldenLogs.OnGoldenLog.Subscribe(_hit => LaunchGolden(_hit.Position)).AddTo(_disposables);
    }

    private void RecordFelled(ForestHit _hit)
    {
        if (_me == null)
        {
            return;
        }

        float _radius = _settings.PullRadius;
        if ((_hit.Position - _me.transform.position).sqrMagnitude > _radius * _radius)
        {
            return;
        }

        // 그 나무가 주는 목재의 하한(인원 보정 빼고). 가방이 는 양과 맞춰 남·일꾼이 벤 나무를 거른다.
        TreePlacement _placement = _forest.PlacementOf(_hit.Index);
        int _wood = Mathf.RoundToInt(_stats.Evaluate(StatType.WoodGain, _forest.RewardFor(_placement)));
        _planner.RecordFelled(_hit.Position, Time.time, _wood);
    }

    // 내 플레이어가 바뀌면 그 가방을 다시 구독한다. 없어지면(나가기) 나는 중인 통나무를 모두 거둔다.
    private void BindPlayer(CoopPlayer _player)
    {
        _countSubscription?.Dispose();
        _countSubscription = null;
        StopAll();
        _pendingGain = 0;
        _me = _player;
        if (_player == null || _player.Backpack == null)
        {
            return;
        }

        _lastCount = _player.Backpack.CountView.CurrentValue;
        _countSubscription = _player.Backpack.CountView.Subscribe(HandleCount);
    }

    private void HandleCount(int _count)
    {
        // 줄어들 때(분쇄기 넣기·회수·순간이동)는 날리지 않는다.
        if (_count > _lastCount)
        {
            _pendingGain += _count - _lastCount;
            if (!_isPullPending)
            {
                _isPullPending = true;
                PullAfterDelayAsync(_cts.Token).Forget();
            }
        }

        _lastCount = _count;
    }

    // 참가자 화면은 가방 개수가 쓰러짐 알림보다 먼저 올 수 있어 조금 기다렸다 맞춘다.
    private async UniTask PullAfterDelayAsync(CancellationToken _token)
    {
        bool _isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(_settings.MatchDelaySeconds), cancellationToken: _token)
            .SuppressCancellationThrow();
        _isPullPending = false;
        int _gain = _pendingGain;
        _pendingGain = 0;
        if (_isCanceled || _me == null)
        {
            return;
        }

        int _count = _planner.Take(_me.transform.position, Time.time, _gain, _starts, out float _scale);
        for (int i = 0; i < _count; i++)
        {
            Launch(_starts[i] + Vector3.up * START_HEIGHT, _scale);
        }

        if (_count > 0)
        {
            _audio.PlaySfx(SoundId.Feed);
        }
    }

    /// <summary>통나무 하나를 소리 없이 날려 둔다(로딩 화면 뒤).</summary>
    public void Warm(Vector3 _point, Vector3 _forward)
    {
        Launch(_point + Vector3.up * START_HEIGHT, 1f);
        LaunchGolden(_point);
    }

    // 보통 통나무로 자리가 차 있어도 날린다(휘두르기에 하나뿐이고, 못 보면 왜 골드가 늘었는지 모른다).
    private void LaunchGolden(Vector3 _position)
    {
        Launch(_position + Vector3.up * START_HEIGHT, _goldenSettings.LogScale, _goldenSettings.FlySeconds, _goldenDrawer);
    }

    private void Launch(Vector3 _start, float _scale)
    {
        if (_flying.Count >= _settings.MaxFlying)
        {
            return;
        }

        Launch(_start, _scale, _settings.FlySeconds, _drawer);
    }

    private void Launch(Vector3 _start, float _scale, float _seconds, FlyingLogDrawer _with)
    {
        Transform _log = _pool.Get();
        float _startScale = _settings.LogScale * _scale;
        Quaternion _startRotation = UnityEngine.Random.rotation;
        Vector3 _spinAxis = UnityEngine.Random.onUnitSphere;
        _log.SetPositionAndRotation(_start, _startRotation);
        _log.localScale = Vector3.one * _startScale;

        Tween _tween = null;
        _tween = DOVirtual.Float(0f, 1f, _seconds, _t => Step(_log, _start, _startRotation, _spinAxis, _startScale, _t))
            .SetEase(Ease.InQuad)
            .OnComplete(() => Finish(_log, _tween));
        _flying.Add((_log, _tween, _with));
    }

    // 매 순간 카메라 아래 도착점을 다시 구해, 내가 움직여도 따라온다. 시작점·꼭대기·도착점 2차 베지어.
    private void Step(Transform _log, Vector3 _start, Quaternion _startRotation, Vector3 _spinAxis, float _startScale, float _t)
    {
        if (_me == null || _me.Camera == null)
        {
            return;
        }

        Transform _camera = _me.Camera.transform;
        Vector3 _target = _camera.position - _camera.up * _settings.TargetDown + _camera.forward * _settings.TargetForward;
        Vector3 _peak = Vector3.Lerp(_start, _target, 0.5f);
        _peak.y = Mathf.Max(_start.y, _target.y) + _settings.ArcHeight;
        float _u = 1f - _t;
        _log.position = _u * _u * _start + 2f * _u * _t * _peak + _t * _t * _target;
        _log.rotation = Quaternion.AngleAxis(MAX_SPIN * _t, _spinAxis) * _startRotation;
        _log.localScale = Vector3.one * (_startScale * Mathf.Lerp(1f, _settings.EndScale, _t));
    }

    private void Finish(Transform _log, Tween _tween)
    {
        int _index = _flying.FindIndex(_entry => _entry.Tween == _tween);
        if (_index < 0)
        {
            return;
        }

        _flying.RemoveAt(_index);
        _pool.Release(_log);
    }

    private void StopAll()
    {
        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            _flying[i].Tween.Kill();
            _pool.Release(_flying[i].Log);
        }

        _flying.Clear();
    }

    private void DrawFlying()
    {
        foreach ((Transform _log, Tween _, FlyingLogDrawer _with) in _flying)
        {
            _with.Draw(_log);
        }
    }

    private Transform CreateLog()
    {
        Transform _log = new GameObject("PulledLog").transform;
        _log.SetParent(_root.transform, false);
        return _log;
    }

    private static void DestroyLog(Transform _log)
    {
        if (_log != null)
        {
            Object.Destroy(_log.gameObject);
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        _disposables.Dispose();
        _countSubscription?.Dispose();
        if (_pool != null)
        {
            StopAll();
            _pool.Dispose();
        }

        if (_root != null)
        {
            Object.Destroy(_root);
        }
    }
}
