using System;
using System.Collections.Generic;
using R3;
using UnityEngine;

// 100만 그루 숲 본체(오브젝트 없음). 배치는 seed와 번호로 계산하고(ForestPlacement), 상태는 ForestState가 든다.
// 서버의 판정과 원격 컴퓨터의 반영이 같은 Hit 길을 쓴다. 나무 오브젝트는 근처만 TreeSpawner가 꺼내 보여 준다.
public sealed class Forest : IForest, IDisposable
{
    private readonly CoopSettings _settings;
    private readonly RelicSettings _relics;
    // 유물 자리 → 유물 번호(RelicSettings 순서)
    private readonly Dictionary<int, int> _relicOrder = new();
    private int[] _relicSlots = Array.Empty<int>();
    private readonly Subject<ForestHit> _onTreeHit = new();
    private readonly Subject<ForestHit> _onTreeFelled = new();
    private readonly Subject<Unit> _onSpawned = new();
    private StageData _stage;

    // 방금 물어본 배치를 기억한다. 한 그루가 맞으면 판정·연출·보상이 같은 배치를 여러 번 묻는다.
    private const int PLACEMENT_CACHE = 4096;
    private readonly TreePlacement[] _placements = new TreePlacement[PLACEMENT_CACHE];
    private readonly int[] _placementKeys = new int[PLACEMENT_CACHE];

    public ForestGrid Grid { get; }
    public ForestState State { get; }
    public int Seed { get; private set; }
    public StageData Stage => _stage;
    public int TreeCount => Grid.TreeCount;
    public int FelledCount => State.FelledCount;

    public Observable<ForestHit> OnTreeHit => _onTreeHit;
    public Observable<ForestHit> OnTreeFelled => _onTreeFelled;
    public Observable<Unit> OnSpawned => _onSpawned;

    public IReadOnlyList<int> RelicSlots => _relicSlots;

    /// <summary>_relics가 null이면 유물 나무가 없는 숲(테스트·옛 씬).</summary>
    public Forest(CoopSettings _settings, RelicSettings _relics)
    {
        this._settings = _settings;
        this._relics = _relics;
        Grid = new ForestGrid(_settings.ForestTreeCount, _settings.TreeSpacing, _settings.TreeChunkCells, _settings.TreeClearRadius, Vector2.zero);
        State = new ForestState(Grid.SlotCount);
        ForgetPlacements();
    }

    /// <summary>숲을 새로 깐다(모두 서 있는 상태). 오브젝트는 만들지 않는다.</summary>
    public void Spawn(StageData _stage, int _seed)
    {
        this._stage = _stage;
        Seed = _seed;
        State.Clear();
        PlaceRelics();
        _onSpawned.OnNext(Unit.Default);
    }

    /// <summary>저장·스냅샷 상태로 맞춘다. 맞음·쓰러짐 연출과 알림 없이 OnSpawned만 발행한다.</summary>
    public void Restore(StageData _stage, int _seed, byte[] _felledBits, IReadOnlyDictionary<int, int> _damaged)
    {
        this._stage = _stage;
        Seed = _seed;
        State.Clear();
        State.SetFelledBits(_felledBits);
        // 유물 자리를 먼저 정해야 MaxHpOf가 맞다.
        PlaceRelics();
        if (_damaged != null)
        {
            foreach (KeyValuePair<int, int> _entry in _damaged)
            {
                // 체력 규칙이 바뀐 옛 세이브: 남은 체력이 지금 최대 체력을 넘지 않게 한다.
                State.SetDamaged(_entry.Key, Mathf.Min(_entry.Value, MaxHpOf(_entry.Key)));
            }
        }

        _onSpawned.OnNext(Unit.Default);
    }

    public bool IsRelic(int _index)
    {
        return _relicOrder.ContainsKey(_index);
    }

    public int RelicSeedsOf(int _index)
    {
        return _relicOrder.TryGetValue(_index, out int _order) ? _relics.Relics[_order].Seeds : 0;
    }

    public int MaxHpOf(int _index)
    {
        int _maxHp = MaxHpFor(PlacementOf(_index));
        return _relicOrder.TryGetValue(_index, out int _order) ? _maxHp * _relics.Relics[_order].HpMultiplier : _maxHp;
    }

    // 유물 자리는 시드로 정해지므로 숲을 깔거나 맞출 때마다 다시 계산한다.
    private void PlaceRelics()
    {
        // 숲이 바뀌면 배치도 달라진다. 유물 자리도 배치에 들어가므로 정하기 전과 후에 모두 잊는다.
        ForgetPlacements();
        _relicSlots = RelicLayout.Compute(Grid, Seed, _relics);
        ForgetPlacements();
        _relicOrder.Clear();
        for (int i = 0; i < _relicSlots.Length; i++)
        {
            _relicOrder[_relicSlots[i]] = i;
        }
    }

    public bool IsStanding(int _index)
    {
        return Grid.Exists(_index) && !State.IsFelled(_index);
    }

    public TreePlacement PlacementOf(int _index)
    {
        int _entry = _index & (PLACEMENT_CACHE - 1);
        if (_placementKeys[_entry] != _index)
        {
            _placements[_entry] = ComputePlacement(_index);
            _placementKeys[_entry] = _index;
        }

        return _placements[_entry];
    }

    private void ForgetPlacements()
    {
        Array.Fill(_placementKeys, -1);
    }

    private TreePlacement ComputePlacement(int _index)
    {
        float _ratio = _stage != null ? _stage.SecondaryRatio : 0f;
        float _wobble = _stage != null ? _stage.BorderWobble : 0f;
        TreePlacement _placement = ForestPlacement.Place(Grid, Seed, _index, _settings.TreeJitter, _settings.TreeBaseScale, _settings.TreeScaleVariation, _ratio, _wobble);
        if (IsRelic(_index))
        {
            return _placement.AsRelic();
        }

        if (_stage == null || _stage.CorruptedCount == 0)
        {
            return _placement;
        }

        return _placement.WithCorruption(CorruptedTreePicker.Pick(DistanceOf(_placement), _stage.CorruptedStarts, _stage.CorruptedBlend, ForestPlacement.CorruptionRoll(Seed, _index)));
    }

    public TreeData DataOf(int _index)
    {
        return DataFor(PlacementOf(_index));
    }

    /// <summary>배치가 이미 있을 때 다시 계산하지 않고 종류를 고른다. 유물 자리면 유물 나무(RelicSettings.Tree), 멀면 오염 나무(StageData).</summary>
    public TreeData DataFor(TreePlacement _placement)
    {
        if (_placement.IsRelic && _relics.Tree != null)
        {
            return _relics.Tree;
        }

        TreeData _corrupted = _stage != null ? _stage.CorruptedTreeAt(_placement.Corruption) : null;
        return _corrupted != null ? _corrupted : StageDataFor(_placement);
    }

    // 체력·보상의 기준. 오염 나무와 유물의 보상은 그 자리에 있었을 숲 나무의 값을 쓴다(유물 체력은 MaxHpFor가 유물 나무로 정한다).
    private TreeData StageDataFor(TreePlacement _placement)
    {
        if (_stage == null)
        {
            return null;
        }

        return _placement.IsSecondary && _stage.SecondaryTree != null ? _stage.SecondaryTree : _stage.PrimaryTree;
    }

    /// <summary>이 자리 나무의 최대 체력. 숲 어디서나 같다. 유물은 유물 나무 체력이 기준이라 어느 자리에 서도 같다.</summary>
    public int MaxHpFor(TreePlacement _placement)
    {
        TreeData _data = _placement.IsRelic && _relics.Tree != null ? _relics.Tree : StageDataFor(_placement);
        return _data != null ? Mathf.Max(1, _data.MaxHp) : 1;
    }

    /// <summary>이 자리 나무를 쓰러뜨렸을 때 기본 보상. 숲 어디서나 같다. 강화·인원 보정은 쓰는 쪽이 곱한다.</summary>
    public int RewardFor(TreePlacement _placement)
    {
        TreeData _data = StageDataFor(_placement);
        return _data != null ? Mathf.Max(1, _data.Reward) : 0;
    }

    private static float DistanceOf(TreePlacement _placement)
    {
        Vector3 _position = _placement.Position;
        return new Vector2(_position.x, _position.z).magnitude;
    }

    /// <summary>중심에서 반지름 안의 서 있는 나무 번호를 모은다. 결과는 먼저 비운다.</summary>
    public void QueryStanding(Vector3 _center, float _radius, List<int> _results)
    {
        Grid.QuerySlots(_center, _radius, _results);
        // 매 프레임 불릴 수 있어 람다 없이 제자리에서 걸러 낸다.
        int _kept = 0;
        for (int _i = 0; _i < _results.Count; _i++)
        {
            if (!State.IsFelled(_results[_i]))
            {
                _results[_kept++] = _results[_i];
            }
        }

        _results.RemoveRange(_kept, _results.Count - _kept);
    }

    public float TrunkRadiusOf(int _index)
    {
        return _settings.TreeTrunkRadius * PlacementOf(_index).Scale;
    }

    /// <summary>공격 구에 줄기가 닿는 서 있는 나무. 흔들린 실제 줄기 위치와 크기별 굵기로 바닥 거리만 잰다.</summary>
    public void QueryHittable(Vector3 _center, float _radius, List<int> _results)
    {
        float _maxTrunk = _settings.TreeTrunkRadius * _settings.TreeBaseScale * (1f + _settings.TreeScaleVariation);
        QueryStanding(_center, _radius + _maxTrunk + _settings.TreeJitter, _results);

        int _kept = 0;
        for (int _i = 0; _i < _results.Count; _i++)
        {
            int _slot = _results[_i];
            TreePlacement _placement = PlacementOf(_slot);
            float _reach = _radius + _settings.TreeTrunkRadius * _placement.Scale;
            float _dx = _placement.Position.x - _center.x;
            float _dz = _placement.Position.z - _center.z;
            if (_dx * _dx + _dz * _dz <= _reach * _reach)
            {
                _results[_kept++] = _slot;
            }
        }

        _results.RemoveRange(_kept, _results.Count - _kept);
    }

    /// <summary>
    /// 번호의 나무를 친다. 서버 판정과 원격 반영이 같이 쓴다. OnTreeHit을 발행하고 쓰러지면 OnTreeFelled도 발행한다.
    /// 없는 자리이거나 이미 쓰러졌으면 아무것도 하지 않고 ForestHit.Ignored를 돌려준다.
    /// </summary>
    public ForestHit Hit(int _index, int _damage, bool _isCritical)
    {
        if (!IsStanding(_index))
        {
            return ForestHit.Ignored;
        }

        TreePlacement _placement = PlacementOf(_index);
        int _maxHp = MaxHpOf(_index);
        bool _isFelled = State.ApplyDamage(_index, _damage, _maxHp);

        var _hit = new ForestHit(_index, _placement.Position, _damage, _isCritical, _isFelled);
        _onTreeHit.OnNext(_hit);
        if (_isFelled)
        {
            _onTreeFelled.OnNext(_hit);
        }

        return _hit;
    }

    public void Dispose()
    {
        _onTreeHit.Dispose();
        _onTreeFelled.Dispose();
        _onSpawned.Dispose();
    }
}
