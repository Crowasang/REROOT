using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 내 도끼가 나무에 닿으면 팔이 잠깐 멈칫한다(내 화면만, 화면은 흔들지 않는다). 휘두르기 한 번에 한 번이다.
// 맞은 결과(IForest.OnTreeHit)에는 누가 쳤는지가 없으므로, 내가 친 직후 내 사거리 안에서 맞은 나무만 내 타격으로 본다.
public sealed class HitFeelPresenter : IStartable, IDisposable
{
    // 참가자는 결과가 호스트를 다녀오므로 이 시간(초)까지 기다린다.
    private const float RESULT_WINDOW = 0.3f;
    // 사거리 끝에 걸친 나무 줄기까지 넉넉히 본다(m).
    private const float REACH_MARGIN = 1.5f;

    private readonly IForest _forest;
    private readonly ILocalPlayer _localPlayer;
    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly HitFeelSettings _settings;
    private readonly IGiantAxeImpacts _giantAxe;
    private readonly GiantAxeSettings _giantAxeSettings;
    private readonly CompositeDisposable _disposables = new();
    private float _strikeTime = float.NegativeInfinity;

    public HitFeelPresenter(IForest _forest, ILocalPlayer _localPlayer, IStatService _stats, PlayerStatsData _data, HitFeelSettings _settings,
        IGiantAxeImpacts _giantAxe, GiantAxeSettings _giantAxeSettings)
    {
        this._forest = _forest;
        this._localPlayer = _localPlayer;
        this._stats = _stats;
        this._data = _data;
        this._settings = _settings;
        this._giantAxe = _giantAxe;
        this._giantAxeSettings = _giantAxeSettings;
    }

    public void Start()
    {
        _localPlayer.Player
            .Select(_player => _player == null || _player.Attack == null ? Observable.Empty<Unit>() : _player.Attack.OnStrike)
            .Switch()
            .Subscribe(_ => _strikeTime = Time.time)
            .AddTo(_disposables);
        _forest.OnTreeHit.Subscribe(HandleTreeHit).AddTo(_disposables);
        _giantAxe.OnImpact.Subscribe(HandleGiantAxe).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    // 길을 여는 도끼가 땅에 박히면 가까이 있는 사람 화면이 모두 흔들린다(멀수록 약하게).
    private void HandleGiantAxe(GiantAxeLane _lane)
    {
        CoopPlayer _player = _localPlayer.Player.CurrentValue;
        if (_player == null || _player.IsCinematic)
        {
            return;
        }

        float _distance = Vector3.Distance(_player.transform.position, _lane.Origin);
        float _degrees = GiantAxeRules.Shake(_giantAxeSettings.ShakeDegrees, _distance, _giantAxeSettings.ShakeRange);
        if (_degrees > 0f)
        {
            _player.Look.Kick(new Vector2(_degrees, UnityEngine.Random.Range(-0.35f, 0.35f) * _degrees), _giantAxeSettings.ShakeSeconds);
        }
    }

    private void HandleTreeHit(ForestHit _hit)
    {
        CoopPlayer _player = _localPlayer.Player.CurrentValue;
        if (_player == null || Time.time - _strikeTime > RESULT_WINDOW)
        {
            return;
        }

        float _reach = _stats.Evaluate(StatType.AttackReach, _data.AttackReach) + _stats.Evaluate(StatType.AttackRadius, _data.AttackRadius) + REACH_MARGIN;
        Vector3 _offset = _hit.Position - _player.transform.position;
        _offset.y = 0f;
        if (_offset.sqrMagnitude > _reach * _reach)
        {
            return;
        }

        // 이번 휘두르기의 손맛은 한 번뿐이다. 같이 맞은 나무나 다른 사람이 친 나무로 또 멈칫하지 않게 한다.
        _strikeTime = float.NegativeInfinity;
        if (!_player.IsCinematic)
        {
            _player.BodyAnimation.HitStop(HitFeel.StopSeconds(_settings.HitStopSeconds, _settings.HitStopMaxRatio, _player.AttacksPerSecond));
        }
    }
}
