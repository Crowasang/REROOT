using System.Collections.Generic;
using R3;
using UnityEngine;

// 100만 그루 숲. 나무는 오브젝트가 아니라 번호로 말한다(같은 seed면 어느 컴퓨터에서든 같은 번호·같은 자리).
// 판정은 서버가 Hit으로 하고, 참가자는 서버가 보낸 결과를 같은 Hit으로 반영한다. 나무 오브젝트는 TreeSpawner가 근처만 꺼낸다.
public interface IForest
{
    int Seed { get; }

    // 이번 숲의 전체 나무 수(쓰러진 것 포함) = CoopSettings.ForestTreeCount(목표 - 세계수 1그루)
    int TreeCount { get; }

    // 이번 숲에서 쓰러진 나무 수
    int FelledCount { get; }

    ForestGrid Grid { get; }
    ForestState State { get; }
    StageData Stage { get; }

    // 나무가 맞을 때마다(쓰러지는 타격 포함, IsFelled로 구분). 소리·파티클·근처 나무 흔들림이 구독한다.
    Observable<ForestHit> OnTreeHit { get; }

    // 나무가 쓰러지는 순간(연출을 기다리지 않는다). 서버의 목재·벤 수가 구독한다.
    Observable<ForestHit> OnTreeFelled { get; }

    // 숲을 새로 깔았거나(Spawn) 저장·스냅샷으로 맞췄을 때(Restore)
    Observable<Unit> OnSpawned { get; }

    // 모두 서 있는 새 숲. 배치·종류 경계를 모두 이 seed에서 만든다.
    void Spawn(StageData _stage, int _seed);

    // 연출·이벤트(OnTreeHit/OnTreeFelled) 없이 저장·스냅샷 상태로 맞춘다.
    void Restore(StageData _stage, int _seed, byte[] _felledBits, IReadOnlyDictionary<int, int> _damaged);

    bool IsStanding(int _index);
    TreePlacement PlacementOf(int _index);
    TreeData DataOf(int _index);
    TreeData DataFor(TreePlacement _placement);

    // 숲 가운데서 멀수록 큰 체력·보상(TreeHardness). 모든 컴퓨터가 배치로 같은 값을 계산한다.
    int MaxHpFor(TreePlacement _placement);
    int RewardFor(TreePlacement _placement);

    // 이 번호 나무의 최대 체력. 유물 나무면 MaxHpFor × 유물 체력 배율(RelicSettings).
    int MaxHpOf(int _index);

    // 이번 숲의 유물 나무 자리(RelicSettings 순서). 숲을 깔거나 맞출 때 시드로 다시 계산한다.
    IReadOnlyList<int> RelicSlots { get; }
    bool IsRelic(int _index);
    // 유물 나무를 찾으면 받는 씨앗. 유물이 아니면 0.
    int RelicSeedsOf(int _index);

    // 줄기 반지름(m). 크기에 따라 다르다.
    float TrunkRadiusOf(int _index);

    // 반지름 안의 서 있는 나무(칸 기준, 넉넉하게). 결과는 먼저 비운다.
    void QueryStanding(Vector3 _center, float _radius, List<int> _results);

    // 공격 구에 줄기가 닿는 서 있는 나무(바닥 거리, 높이는 보지 않는다). 결과는 먼저 비운다.
    void QueryHittable(Vector3 _center, float _radius, List<int> _results);

    // 번호의 나무를 친다. 없는 자리나 이미 쓰러진 나무면 ForestHit.Ignored.
    ForestHit Hit(int _index, int _damage, bool _isCritical);
}
