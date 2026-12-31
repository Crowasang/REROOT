using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// 굴러가는 통나무. 나무를 벤 휘두르기마다 한 번 굴려, 맞으면 벤 자리 끝에서 큰 통나무가 보는 쪽으로 굴러가며 닿는 나무를 앞에서부터 쓰러뜨린다.
// 보통 나무는 한 번에 쓰러지고, 유물 나무는 휘두르기 피해만 받는다. 서버에서만 돈다.
// 통나무가 구르는 동안만 네트워크 틱을 받고, 틱마다 상한만큼만 친다(CleansingWaveQueue).
public sealed class RollingLogSkill : ISwingSkill, IDisposable
{
    private sealed class Roll
    {
        public readonly CleansingWaveQueue Queue = new();
        public ulong Owner;
        public int Damage;
        public double StartAt;
        public float Length;
    }

    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly IForest _forest;
    private readonly ServerHitDealer _dealer;
    private readonly CoopSettings _coopSettings;
    private readonly RollingLogSettings _settings;
    private readonly SkillEffects _effects;
    private readonly NetworkManager _networkManager;
    private readonly List<Roll> _rolls = new();
    private readonly Stack<Roll> _idle = new();
    private readonly List<int> _trees = new();

    // 틱을 받는 중이면 그 틱 시스템. 접속이 닫히며 NetworkManager가 먼저 비어도 해제할 수 있게 들고 있는다.
    private NetworkTickSystem _tickSystem;

    public RollingLogSkill(IStatService _stats, PlayerStatsData _data, IForest _forest, ServerHitDealer _dealer, CoopSettings _coopSettings,
        RollingLogSettings _settings, SkillEffects _effects, NetworkManager _networkManager)
    {
        this._stats = _stats;
        this._data = _data;
        this._forest = _forest;
        this._dealer = _dealer;
        this._coopSettings = _coopSettings;
        this._settings = _settings;
        this._effects = _effects;
        this._networkManager = _networkManager;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (_context.FelledPositions.Count == 0 || _rolls.Count >= _settings.MaxActive
            || !ChanceRoll.Hit(_stats.Evaluate(StatType.RollingLogChance, 0f), UnityEngine.Random.value)
            || !TryPlan(_context, out GiantAxeLane _lane))
        {
            return;
        }

        Roll _roll = _idle.Count > 0 ? _idle.Pop() : new Roll();
        _roll.Queue.Begin(_trees, _index => _lane.Along(_forest.PlacementOf(_index).Position));
        _roll.Owner = _context.OwnerClientId;
        _roll.Damage = _context.Damage;
        _roll.StartAt = _networkManager.ServerTime.Time;
        _roll.Length = _lane.Length;
        _rolls.Add(_roll);
        _effects.PlayRollingLog(_lane);
        if (_tickSystem == null)
        {
            _tickSystem = _networkManager.NetworkTickSystem;
            _tickSystem.Tick += HandleTick;
        }
    }

    // 벤 자리의 앞쪽 끝에서 출발하고, 공터 앞이나 마지막 나무 뒤에서 멈춘다. 앞에 나무가 없으면 구르지 않는다. 칠 나무는 _trees에 담는다.
    private bool TryPlan(in SwingContext _context, out GiantAxeLane _lane)
    {
        float _width = Mathf.Max(_settings.MinWidth, _stats.Evaluate(StatType.AttackRadius, _data.AttackRadius) * _settings.WidthShare);
        float _distance = _stats.Evaluate(StatType.RollingLogDistance, _settings.BaseDistance);
        if (!GiantAxeLane.TryCreate(_context.AttackPoint, _context.Forward, _distance, _width, out _lane))
        {
            return false;
        }

        float _front = 0f;
        foreach (Vector3 _position in _context.FelledPositions)
        {
            _front = Mathf.Max(_front, _lane.Along(_position));
        }

        Vector3 _start = _lane.Origin + _lane.Forward * _front;
        _start.y = 0f;
        float _reach = RollingLogPath.Reach(_start, _lane.Forward, _distance, _coopSettings.TreeClearRadius);
        if (!GiantAxeLane.TryCreate(_start, _lane.Forward, _reach, _width, out GiantAxeLane _full))
        {
            return false;
        }

        _forest.QueryStanding(_full.Middle, _full.QueryRadius, _trees);
        float _last = 0f;
        for (int i = _trees.Count - 1; i >= 0; i--)
        {
            Vector3 _position = _forest.PlacementOf(_trees[i]).Position;
            if (_full.Contains(_position, _forest.TrunkRadiusOf(_trees[i])))
            {
                _last = Mathf.Max(_last, _full.Along(_position));
                continue;
            }

            _trees[i] = _trees[^1];
            _trees.RemoveAt(_trees.Count - 1);
        }

        return _trees.Count > 0
            && GiantAxeLane.TryCreate(_start, _lane.Forward, RollingLogPath.StopAt(_last, _reach, _settings.StopMargin), _width, out _lane);
    }

    // 통나무가 지나간 나무를 친다. 그사이 남이 먼저 쓰러뜨린 나무는 건너뛴다.
    private void HandleTick()
    {
        double _now = _networkManager.ServerTime.Time;
        for (int i = _rolls.Count - 1; i >= 0; i--)
        {
            Roll _roll = _rolls[i];
            _roll.Queue.Take((float)(_now - _roll.StartAt), _roll.Length, _roll.Length / _settings.Speed, _settings.MaxFellsPerTick, _trees);
            foreach (int _index in _trees)
            {
                if (_forest.IsStanding(_index))
                {
                    int _damage = _forest.IsRelic(_index) ? _roll.Damage : Mathf.Max(_roll.Damage, _forest.MaxHpOf(_index));
                    _dealer.DealTree(_roll.Owner, _index, _damage, 0f, 1f);
                }
            }

            if (_roll.Queue.IsDone)
            {
                _rolls.RemoveAt(i);
                _idle.Push(_roll);
            }
        }

        if (_rolls.Count == 0)
        {
            StopTicking();
        }
    }

    private void StopTicking()
    {
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }
    }

    public void Dispose()
    {
        _rolls.Clear();
        StopTicking();
    }
}
