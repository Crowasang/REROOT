using System;
using System.Collections.Generic;
using R3;
using UnityEngine;

// 테스트용 숲: 전체·벤 나무 수, 쓰러짐·깔림 알림, 숲 칸(세계수 자리), 쓰러진 칸·유물 칸만 쓴다. 나머지는 쓰지 않는다.
internal sealed class FakeForest : IForest
{
    public readonly Subject<ForestHit> Felled = new();
    public readonly Subject<Unit> Spawned = new();
    public int TreeCountValue = 1000;
    public int FelledCountValue;
    public ForestGrid GridValue;
    public readonly HashSet<int> FelledSet = new();
    public readonly List<int> RelicList = new();

    public int Seed => 0;
    public int TreeCount => TreeCountValue;
    public int FelledCount => FelledCountValue;
    public ForestGrid Grid => GridValue;
    public ForestState State => null;
    public StageData Stage => null;
    public Observable<ForestHit> OnTreeHit => Observable.Empty<ForestHit>();
    public Observable<ForestHit> OnTreeFelled => Felled;
    public Observable<Unit> OnSpawned => Spawned;

    public void Spawn(StageData _stage, int _seed) => throw new NotSupportedException();
    public void Restore(StageData _stage, int _seed, byte[] _felledBits, IReadOnlyDictionary<int, int> _damaged) => throw new NotSupportedException();
    public bool IsStanding(int _index) => !FelledSet.Contains(_index);
    public TreePlacement PlacementOf(int _index) => throw new NotSupportedException();
    public TreeData DataOf(int _index) => null;
    public TreeData DataFor(TreePlacement _placement) => null;
    public int MaxHpFor(TreePlacement _placement) => 0;
    public int RewardFor(TreePlacement _placement) => 0;
    public int MaxHpOf(int _index) => 0;
    public IReadOnlyList<int> RelicSlots => RelicList;
    public bool IsRelic(int _index) => RelicList.Contains(_index);
    public int RelicSeedsOf(int _index) => 0;
    public float TrunkRadiusOf(int _index) => 0f;
    public void QueryStanding(Vector3 _center, float _radius, List<int> _results) => _results.Clear();
    public void QueryHittable(Vector3 _center, float _radius, List<int> _results) => _results.Clear();
    public ForestHit Hit(int _index, int _damage, bool _isCritical) => throw new NotSupportedException();
}
