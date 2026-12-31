using System.Collections.Generic;
using DG.Tweening;
using R3;
using UnityEngine;
using VContainer;

// 굴러가는 통나무 연출(모든 화면). 판정은 서버의 RollingLogSkill이 하고, SkillEffects가 RPC로 받은 길만 넘겨준다.
// 서버와 같은 속도로 굴러 통나무가 닿을 때 나무가 쓰러져 보인다. 렌더러를 켜고 끄지 않으려고 직접 그린다(FlyingLogDrawer).
public class RollingLogView : MonoBehaviour, IRollingLogs
{
    // 로딩 화면 뒤에서 한 번 그려 두는 시간(초)
    private const float WARM_SECONDS = 0.2f;

    private sealed class Rolling
    {
        public GiantAxeLane Lane;
        public float Radius;
        public float Time;
        public float DustedTo;
    }

    [Tooltip("흙먼지(길을 여는 도끼와 같은 파티클을 쓴다)")]
    [SerializeField] private ParticleSystem _dust;

    private readonly List<Rolling> _logs = new();
    private readonly Subject<GiantAxeLane> _onRoll = new();
    private RollingLogSettings _settings;
    private FlyingLogDrawer _drawer;
    // 모델을 길이 1·반지름 1로 맞추고 누운 축을 X로 돌리는 행렬
    private Matrix4x4 _unitLog;

    public Observable<GiantAxeLane> OnRoll => _onRoll;

    [Inject]
    public void Construct(RollingLogSettings _settings)
    {
        this._settings = _settings;
        _drawer = new FlyingLogDrawer(_settings.LogMesh, _settings.LogMaterial, 0, true, true);
        _unitLog = RollingLogMesh.Unit(_settings.LogMesh.bounds);
        Observable.EveryUpdate(UnityFrameProvider.PreLateUpdate).Subscribe(_ => Draw()).AddTo(this);
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        _onRoll.Dispose();
    }

    public void Play(GiantAxeLane _lane)
    {
        Launch(_lane, _lane.Length / _settings.Speed + _settings.VanishSeconds);
        _onRoll.OnNext(_lane);
    }

    /// <summary>로딩 화면 뒤에서 소리 없이 한 번 그려 둔다.</summary>
    public void Warm(GiantAxeLane _lane)
    {
        Launch(_lane, WARM_SECONDS);
    }

    private void Launch(GiantAxeLane _lane, float _seconds)
    {
        Rolling _log = new()
        {
            Lane = _lane,
            Radius = RollingLogPath.LogRadius(_lane.Width, _settings.RadiusShare, _settings.MinRadius, _settings.MaxRadius),
        };
        _logs.Add(_log);
        DOVirtual.Float(0f, _seconds, _seconds, _time => Step(_log, _time))
            .SetEase(Ease.Linear)
            .SetTarget(this)
            .OnComplete(() => _logs.Remove(_log));
    }

    private void Step(Rolling _log, float _time)
    {
        _log.Time = _time;
        float _rolled = Mathf.Min(_log.Lane.Length, _time * _settings.Speed);
        EmitDust(_log.Lane, _log.DustedTo, _rolled);
        _log.DustedTo = _rolled;
    }

    private void Draw()
    {
        foreach (Rolling _log in _logs)
        {
            _drawer.Draw(Pose(_log));
        }
    }

    private Matrix4x4 Pose(Rolling _log)
    {
        GiantAxeLane _lane = _log.Lane;
        float _rolled = Mathf.Min(_lane.Length, _log.Time * _settings.Speed);
        float _over = _log.Time - _lane.Length / _settings.Speed;
        float _left = Mathf.Clamp01(1f - _over / _settings.VanishSeconds);
        float _radius = Mathf.Max(0.001f, _log.Radius * _left);
        float _hop = Mathf.Abs(Mathf.Sin(_rolled / _settings.HopDistance * Mathf.PI)) * _log.Radius * _settings.HopShare;
        Vector3 _position = _lane.Origin + _lane.Forward * _rolled;
        _position.y = _radius + _hop * _left;
        // X가 통나무 길이 방향이다. 앞으로 구르면 X축으로 돈다.
        Quaternion _rotation = Quaternion.LookRotation(_lane.Forward, Vector3.up)
            * Quaternion.AngleAxis(RollingLogPath.Degrees(_rolled, _log.Radius), Vector3.right);
        return Matrix4x4.TRS(_position, _rotation, new Vector3(_lane.Width * _left, _radius, _radius)) * _unitLog;
    }

    // 지난 프레임부터 굴러온 구간에, 통나무 뒤로 흙먼지를 놓는다.
    private void EmitDust(GiantAxeLane _lane, float _from, float _to)
    {
        if (_dust == null || _to <= _from)
        {
            return;
        }

        float _amount = (_to - _from) * _settings.DustPerMeter;
        int _count = Mathf.FloorToInt(_amount) + (Random.value < _amount % 1f ? 1 : 0);
        Vector3 _side = Vector3.Cross(Vector3.up, _lane.Forward);
        ParticleSystem.EmitParams _params = new();
        for (int i = 0; i < _count; i++)
        {
            Vector3 _position = _lane.Origin + _lane.Forward * Random.Range(_from, _to) + _side * (Random.Range(-0.5f, 0.5f) * _lane.Width);
            _position.y = 0.3f;
            _params.position = _position;
            _params.velocity = -_lane.Forward * Random.Range(0.5f, 2f) + Vector3.up * Random.Range(1f, 2.5f);
            _dust.Emit(_params, 1);
        }
    }
}
