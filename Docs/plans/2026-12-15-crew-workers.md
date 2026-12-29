# 일꾼(Crew) 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 골드로 고용하는 일꾼(최대 5명)이 호스트에서 숲 가장자리 나무를 베어 가방에 담고, 가방이 차면 분쇄기로 걸어가 넣어 팀 골드를 올린다.

**Architecture:** 판단·계산은 순수 클래스(`CrewMath`, `CrewIds`, `CrewTargetPicker`, `CrewBrain`, `FellerRoute`, `CrewRoster`)로 빼서 EditMode로 테스트한다. 일꾼 몸은 서버 권한 네트워크 오브젝트(`CrewWorker` + `CrewAnimator`)이고, 씬 진입점 `CrewDirector`가 `CrewCount` 스탯과 판 상태에 맞춰 스폰/디스폰하고 나무 예약을 맡는다. 기존 목재 보상(`WoodChunkSpawner`), 회수(`WoodRecaller`), 분쇄기(`GrinderMachine`)는 넓히기만 한다.

**Tech Stack:** Unity 6000.3, NGO(서버 권한 `NetworkTransform`), VContainer, R3, NUnit EditMode, VARCO 3D + Blender.

**Spec:** `Docs/specs/2026-12-15-crew-workers-design.md`

## Global Constraints

- `Update`/`FixedUpdate`/`LateUpdate`/`ITickable` 금지. 매 프레임 이동은 R3 `Observable.EveryUpdate()` + `.AddTo`, 서버 틱 일은 `NetworkTickSystem.Tick`(스폰 때 구독, 디스폰 때 해제).
- 숫자는 SO(`Data/Coop/CrewSettings_01_Default`)에만. 런타임에 SO 값을 바꾸지 않는다.
- 새 `StatType`은 끝에: `CrewCount` = 36, `CrewEfficiency` = 37. 새 `UpgradeCategory.Crew` = 5.
- 화면 글은 영어로 쓰고 `LocalizationTable_01_Default`에 한국어. 탭 이름 "Crew"/"일꾼". 팀 골드는 "gold"/"골드"로 쓴다("money"/"돈" 금지).
- 일꾼이 받는 팀 강화: `AttackDamage`, `AttacksPerSecond`, `MoveSpeed`, `BackpackCapacity`. 받지 않는 것: 스킬 전부, `CritChance`, `AttackRadius`, `WoodToGrinder`, 순간이동. 뿌리 회수는 받는다.
- 일꾼 휘두르기 간격 = 1 / (`AttacksPerSecond` 평가값 × `CrewEfficiency` 평가값). 피해 = `AttackDamage` 평가값(최소 1).
- 주석·커밋은 한국어(`feat:`/`fix:`/`doc:`), 커밋 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. 파일은 이름으로 골라 스테이징(`ProjectSettings`, `Packages/`, `Assets/DefaultNetworkPrefabs.asset`, `Art/Varco/`, `ArtSource/`, `Assets/_Recovery/` 금지).
- 테스트 실행: Unity MCP `Unity_RunCommand`로 `TestRunnerApi`(EditMode) 전체 실행. 기준 699개 통과에서 늘어난다.
- 120fps 이상. 일꾼 모델 삼각형 5,000개 이하, 텍스처 1장(1024).

## Review Focus

1. 일꾼이 걸어가는 동안 맡은 나무를 플레이어가 먼저 쓰러뜨림 → 예약을 풀고 다른 나무로 간다(멈추거나 허공을 치지 않는다). → Task 3 테스트
2. 분쇄기로 돌아가는 중 뿌리 회수가 가방을 0으로 만듦 → 분쇄기까지 가지 않고 다시 나무로 간다. → Task 3 테스트
3. 숲을 다 벤(`Cleared`) 판에서 일꾼을 고용 → 스폰은 되고 분쇄기 옆에서 쉰다. `Planting`/`Ended`에서는 0명. → Task 1 `CrewMath.ActiveCount` 테스트
4. 일꾼 번호가 플레이어 clientId(0, 1, 2…)와 겹침 → 목재가 엉뚱한 가방으로 감. → Task 1 `CrewIds` 테스트
5. 일꾼이 쓰러뜨린 나무 + `WoodToGrinder` 보유 → 일꾼 가방으로 간다(분쇄기 직행 아님). 플레이어는 지금처럼 분쇄기 직행. → Task 4 `FellerRoute` 테스트

---

### Task 1: 스탯·탭 번호, 설정 SO, 계산(`CrewMath`, `CrewIds`)

**Files:**
- Modify: `Assets/_Project/Scripts/Core/Stats/StatType.cs`(끝에 `CrewCount`, `CrewEfficiency`, 한국어 주석)
- Modify: `Assets/_Project/Scripts/Upgrade/UpgradeCategory.cs`(끝에 `Crew`)
- Create: `Assets/_Project/Scripts/Data/CrewSettings.cs`, `Assets/_Project/Data/Coop/CrewSettings_01_Default.asset`
- Create: `Assets/_Project/Scripts/Coop/Crew/CrewMath.cs`, `Assets/_Project/Scripts/Coop/Crew/CrewIds.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/CrewMathTests.cs`, `CrewIdsTests.cs`

**Interfaces:**
- Produces:
  - `CrewSettings : ScriptableObject` 읽기 전용 속성: `float BaseEfficiency`(0.2), `float ChopDistance`(1.6), `float UnloadDistance`(2.0), `float GrinderStandRadius`(3), `float SearchStartRadius`(20), `float MaxSearchRadius`(1500), `int MaxCrew`(5), `float TurnSpeedDegrees`(540). `[CreateAssetMenu]` 경로 `REROOT/Coop/Crew Settings`.
  - `static float CrewMath.SwingInterval(float _attacksPerSecond, float _efficiency)`
  - `static int CrewMath.ActiveCount(CoopRunState _state, float _crewCountStat, int _maxCrew)`
  - `static bool CrewMath.CanWork(CoopRunState _state)` — `Playing`일 때만 true
  - `const int CrewIds.MAX_SLOTS = 64`, `static ulong CrewIds.ToAttackerId(int _slot)`(= `ulong.MaxValue - (ulong)_slot`), `static bool CrewIds.TryGetSlot(ulong _attackerId, out int _slot)`

- [ ] **Step 1: 실패 테스트 쓰기**

```csharp
// CrewMathTests
[Test] public void SwingInterval_IsInverseOfSpeedTimesEfficiency() => Assert.AreEqual(1f / (2f * 0.5f), CrewMath.SwingInterval(2f, 0.5f), 0.0001f);
[Test] public void SwingInterval_ZeroEfficiency_IsClampedNotInfinite() => Assert.AreEqual(1f / 0.01f, CrewMath.SwingInterval(1f, 0f), 0.0001f); // 곱이 0.01 아래면 0.01로
[Test] public void ActiveCount_Playing_IsStatRoundedDownAndCapped() { Assert.AreEqual(3, CrewMath.ActiveCount(CoopRunState.Playing, 3.4f, 5)); Assert.AreEqual(5, CrewMath.ActiveCount(CoopRunState.Playing, 9f, 5)); }
[Test] public void ActiveCount_Cleared_KeepsCrew() => Assert.AreEqual(2, CrewMath.ActiveCount(CoopRunState.Cleared, 2f, 5));
[Test] public void ActiveCount_PlantingEndedRerooting_IsZero() { foreach (var s in new[] { CoopRunState.Planting, CoopRunState.Ended, CoopRunState.Rerooting }) Assert.AreEqual(0, CrewMath.ActiveCount(s, 5f, 5)); }
[Test] public void CanWork_OnlyWhilePlaying() { Assert.IsTrue(CrewMath.CanWork(CoopRunState.Playing)); Assert.IsFalse(CrewMath.CanWork(CoopRunState.Cleared)); }
// CrewIdsTests
[Test] public void ToAttackerId_RoundTrips() { Assert.IsTrue(CrewIds.TryGetSlot(CrewIds.ToAttackerId(3), out int s)); Assert.AreEqual(3, s); }
[Test] public void PlayerClientIds_AreNotCrew() { foreach (ulong id in new ulong[] { 0, 1, 2, 3, 1000 }) Assert.IsFalse(CrewIds.TryGetSlot(id, out _)); }
[Test] public void SlotsBeyondMax_AreNotCrew() => Assert.IsFalse(CrewIds.TryGetSlot(ulong.MaxValue - CrewIds.MAX_SLOTS, out _));
```

- [ ] **Step 2: 테스트 실행 → 컴파일 실패 확인** (Expected: `CrewMath`/`CrewIds` 없음)
- [ ] **Step 3: 위 Produces대로 구현.** 에셋은 Unity에서 만들고 기본값을 위 괄호 값으로.
- [ ] **Step 4: 전체 테스트 실행** — Expected: 전부 통과(새 9개 포함), 콘솔 오류 없음
- [ ] **Step 5: 커밋** `feat: 일꾼 스탯·설정·계산 추가`

### Task 2: 나무 고르기(`CrewTargetPicker`)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/Crew/CrewTargetPicker.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/CrewTargetPickerTests.cs`

**Interfaces:**
- Produces: `static bool CrewTargetPicker.TryPick(Vector3 _from, IReadOnlyList<int> _candidates, Func<int, Vector3> _positionOf, ICollection<int> _reserved, out int _index)` — 예약 안 된 후보 중 수평(xz) 거리가 가장 가까운 것, 같은 거리면 번호가 작은 것. 후보가 없거나 전부 예약이면 false.

- [ ] **Step 1: 실패 테스트** — `Picks_Nearest`(위치 (5,0,0)/(2,0,0)/(9,0,0) → 두 번째 번호), `Skips_Reserved`(가장 가까운 번호가 예약 → 다음), `Tie_PicksSmallerIndex`(번호 7과 3이 같은 거리 → 3), `IgnoresHeight`(y만 다른 후보는 같은 거리), `Empty_OrAllReserved_ReturnsFalse`.
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: 구현**(한 번 훑기, 할당 없음)
- [ ] **Step 4: 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 일꾼 나무 고르기 계산`

### Task 3: 일꾼 판단(`CrewBrain`)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/Crew/CrewState.cs`(`enum CrewState { Idle, GoToTree, Chop, GoToGrinder, Unload }`), `CrewSnapshot.cs`, `CrewBrain.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/CrewBrainTests.cs`

**Interfaces:**
- Produces:
  - `readonly struct CrewSnapshot(bool CanWork, bool HasTarget, bool TargetStanding, bool AtTarget, bool BackpackFull, bool BackpackEmpty, bool AtGrinder, bool FeedDone)`(생성자 순서 그대로, 읽기 전용 속성)
  - `static CrewState CrewBrain.Next(CrewState _current, in CrewSnapshot _s)`
  - 규칙(위에서부터 먼저 맞는 것):
    1. `!CanWork` → 가방이 비었으면 `Idle`, 아니면 `GoToGrinder`(Unload 중이면 `Unload` 유지, `FeedDone`이면 `Idle`)
    2. `Unload`: `FeedDone || BackpackEmpty` → `GoToTree`, 아니면 `Unload`
    3. `GoToGrinder`: `BackpackEmpty` → `GoToTree`; `AtGrinder` → `Unload`; 아니면 유지
    4. `BackpackFull` → `GoToGrinder`
    5. `!HasTarget || !TargetStanding` → `GoToTree`(호출 쪽이 새로 고른다; 고를 나무가 없으면 호출 쪽이 `Idle`)
    6. `AtTarget` → `Chop`, 아니면 `GoToTree`
  - `Idle`에서 `CanWork`이면 5~6으로 이어진다.

- [ ] **Step 1: 실패 테스트** — `Idle_WhenCannotWork_AndEmpty`, `CannotWork_WithWood_GoesToGrinder`(Cleared에서도 가방은 비운다), `Arrived_StartsChop`, `FullBackpack_GoesToGrinder`, `TargetFelledByOther_RepicksTree`(Chop + `TargetStanding=false` → GoToTree), `RecallEmptiedBackpack_OnWayToGrinder_ReturnsToTree`, `AtGrinder_Unloads`, `UnloadDone_GoesBackToTree`, `Unload_KeepsGoingUntilDone`.
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: 구현**
- [ ] **Step 4: 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 일꾼 판단 상태 기계`

### Task 4: 일꾼 명단과 목재 보상 길(`CrewRoster`, `FellerRoute`, `WoodChunkSpawner`)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/Crew/ICrewMember.cs`, `ICrewRoster.cs`, `CrewRoster.cs`, `FellerRoute.cs`
- Modify: `Assets/_Project/Scripts/Coop/WoodChunkSpawner.cs`(`HandleTreeFelled`, `GiveToFeller`), `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs`(`Register<CrewRoster>(Singleton).As<ICrewRoster>()`)
- Test: `CrewRosterTests.cs`, `FellerRouteTests.cs`

**Interfaces:**
- Produces:
  - `interface ICrewMember { int Slot { get; } Vector3 Position { get; } int WoodCount { get; } int ServerAddAll(int _amount); int ServerTake(int _amount); }`
  - `interface ICrewRoster { IReadOnlyList<ICrewMember> Members { get; } bool TryGet(ulong _attackerId, out ICrewMember _member); void Add(ICrewMember _member); void Remove(ICrewMember _member); bool TryReserve(int _treeIndex); void Release(int _treeIndex); ICollection<int> Reserved { get; } void ServerClearAll(); }` — `ServerClearAll`은 모든 멤버 가방을 `ServerTake(int.MaxValue)`로 비우고 예약을 지운다.
  - `enum FellerRouteKind { CrewBackpack, Grinder, PlayerBackpack }`, `static FellerRouteKind FellerRoute.For(bool _isCrew, bool _woodToGrinder)` — 일꾼이면 늘 `CrewBackpack`.
- `WoodChunkSpawner`: 장부에서 친 사람을 **먼저** 꺼내(`TryTake`) `CrewIds.TryGetSlot` + `ICrewRoster.TryGet`으로 일꾼인지 보고 `FellerRoute.For`대로 보낸다. 일꾼 가방은 `ServerAddAll`(용량 넘어도). 일꾼이 사라졌으면 바닥에 떨군다(지금 플레이어가 나간 경우와 같다).

- [ ] **Step 1: 실패 테스트** — `FellerRoute`: (true,true)→CrewBackpack, (true,false)→CrewBackpack, (false,true)→Grinder, (false,false)→PlayerBackpack. `CrewRoster`: `TryGet_FindsBySlotAttackerId`, `TryGet_PlayerId_False`, `Reserve_Twice_SecondFails`, `Release_AllowsReserveAgain`, `ClearAll_EmptiesBackpacksAndReservations`(가짜 `ICrewMember` 사용).
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: 구현 + `WoodChunkSpawner` 수정 + 등록**
- [ ] **Step 4: 전체 테스트 통과, 콘솔 오류 없음**
- [ ] **Step 5: 커밋** `feat: 일꾼이 벤 나무 목재는 일꾼 가방으로`

### Task 5: 뿌리 회수·분쇄기 넣기·판 초기화에 일꾼 넣기

**Files:**
- Modify: `Assets/_Project/Scripts/Coop/WoodRecaller.cs`(`ICrewRoster` 주입, `RecallAll`이 `Members`도 같은 `WoodRecall.TakeAmount`로 회수, 연출은 플레이어와 같은 순간이동 연출을 멤버 `Position`에서)
- Modify: `Assets/_Project/Scripts/Coop/IGrindZone.cs`, `GrinderMachine.cs`
- Modify: `Assets/_Project/Scripts/Coop/CoopRunSync.cs`(`ResetRun`에서 `_crew.ServerClearAll()`)

**Interfaces:**
- Produces: `IGrindZone.ServerFeed(NetworkObject _source, int _amount)` — 서버 전용. 가방에서 이미 뺀 양을 넣기 대기열(`_feedQueue`, 도착 `now + FeedFlightSeconds`)에 넣고 넣기 연출을 보낸다. 연출 묶음(`_feedFx`) 키를 `CoopPlayer`에서 `NetworkObject`로 바꿔 플레이어·일꾼이 같이 쓴다. `PlayFeedRpc`의 내 화면 판정은 `IsOwner && TryGetComponent<CoopPlayer>`(호스트 화면에서 일꾼을 내 것으로 보지 않게).
- 일꾼 넣기 속도는 Task 6에서 `FeedRate.PerSecond(capacity, count, FeedEmptySeconds, FeedSpeed 평가값, FeedWoodPerSecond)` + `Grinder` 틱으로 계산해 `ServerFeed`를 부른다(분쇄기 범위 트리거는 쓰지 않는다).

- [ ] **Step 1: 구현**(순수 계산이 새로 없음: 회수량 `WoodRecall`, 넣기 속도 `FeedRate`는 이미 테스트됨)
- [ ] **Step 2: 전체 테스트 통과, 콘솔 오류 없음**(플레이어 넣기 회귀는 Task 7 플레이 확인에서)
- [ ] **Step 3: 커밋** `feat: 뿌리 회수·분쇄기 넣기를 일꾼도 쓰게`

### Task 6: 일꾼 몸(`CrewWorker`, `CrewAnimator`, `CrewDirector`)과 임시 프리팹

**Files:**
- Create: `Assets/_Project/Scripts/Coop/Crew/CrewWorker.cs`(NetworkBehaviour, `ICrewMember`), `CrewAnimator.cs`(NetworkBehaviour), `CrewDirector.cs`(진입점)
- Create: `Assets/_Project/Scripts/Editor/CrewWorkerPrefabBuilder.cs`(메뉴 `REROOT/Coop/Build Crew Worker`) → `Assets/_Project/Prefabs/Coop/CrewWorker.prefab`
- Modify: `CoopLifetimeScope.cs`(`RegisterInstance(_crewSettings)`, `RegisterEntryPoint<CrewDirector>().WithParameter(_crewWorkerPrefab)`), CoopScene(필드 연결, `_injectedPrefabs`에 프리팹 추가)

**Interfaces:**
- Consumes: Task 1~5 전부, `ServerHitDealer.DealTree(ulong, int, int, float, float)`, `IForest.QueryStanding(Vector3, float, List<int>)`, `IForest.PlacementOf(int).Position`, `IForest.IsStanding(int)`, `IStatService.Evaluate`, `ICoopRun.State`, `IGrindZone.DropPoint`/`ServerFeed`.
- Produces:
  - `CrewWorker`: 서버에서 `Observable.EveryUpdate()`로 `CrewBrain.Next` → 이동(xz 직선, y=0, `MoveSpeed` 평가값, 바라보는 방향은 `TurnSpeedDegrees`로 돌림) / 베기(`CrewMath.SwingInterval`마다 `DealTree(CrewIds.ToAttackerId(Slot), 나무, max(1, round(AttackDamage)), 0, 1)`) / 넣기(Task 5). 가방은 서버 `Backpack`(용량 = `BackpackCapacity` 평가값, `IStatService.OnChanged`마다 갱신). `public void ServerInit(int _slot)`.
  - `CrewAnimator`: 서버 쓰기 `NetworkVariable<float>` 이동 속도, `NetworkVariable<int>` 휘두른 횟수; 모든 화면이 `Speed` 설정과 `Chop` 상태 재생(`PlayerAnimationMath.ChopPlaybackSpeed(clip 길이, 초당 휘두르기)`). 컨트롤러는 `Animations/Player/PlayerAnimator.controller` 재사용.
  - `CrewDirector`(서버): `IStatService.OnChanged`·`ICoopRun.State`가 바뀔 때 `CrewMath.ActiveCount`에 맞춰 슬롯 0부터 `InstantiateAndSpawn`/`Despawn`. 시작 자리는 `DropPoint`(y=0) 둘레 `GrinderStandRadius`에 슬롯별 각도. 나무 고르기: `SearchStartRadius`에서 두 배씩 `MaxSearchRadius`까지 `QueryStanding` → `CrewTargetPicker.TryPick` → `ICrewRoster.TryReserve`. 디스폰·서버 정지 때 예약 해제.
  - 프리팹(임시 몸): `NetworkObject` + 서버 권한 `NetworkTransform`(위치 xz, 회전 y만, 보간 켜기, 보내기 빈도 낮게) + `CrewWorker` + `CrewAnimator` + 플레이어 몸 모델(주황으로 물들인 재질) + 오른손 뼈에 플레이어 도끼 모델. 콜라이더 없음.

- [ ] **Step 1: 구현 + 빌더 실행 + 씬 연결**
- [ ] **Step 2: 전체 테스트 통과, 콘솔 오류 없음**
- [ ] **Step 3: 플레이 확인(사용자에게 먼저 알리고, 세이브 백업 후)** — 호스트 시작 → 카드가 아직 없으므로 개발용 값으로(`CrewDirector`의 에디터 전용 `[ContextMenu("Dev: Crew +1")]`이 서버에서 `ActiveCount`에 더할 수를 1 올린다. 빌드에는 들어가지 않는다): 일꾼이 나무로 걸어가 베고, 나무 수가 오르고, 가방이 차면 분쇄기로 와서 넣고 골드가 오른다. 캡처 1장. 끝나면 세이브 복구.
- [ ] **Step 4: 커밋** `feat: 일꾼 몸·이동·베기와 고용 수에 맞춘 스폰`

### Task 7: 밸런스(시뮬레이터)와 강화 카드

**Files:**
- Modify: `ArtSource/Scripts/balance/balance_sim.py`(깃 밖: 커밋하지 않음)
- Create: `Assets/_Project/Data/Upgrades/Coop/CoopUpgrade_59_CrewHire1.asset` ~ `_63_CrewHire5`, `_64_CrewAxe1` ~ `_68_CrewAxe5`
- Modify: `UpgradeCatalog_02_Coop.asset`, `CoopUpgradePanelBuilder.cs`(탭 줄 `(UpgradeCategory.Crew, "Crew", 색)` — Seeds 탭 앞), `LocalizationTable_01_Default.asset`, `CrewSettings_01_Default.asset`(조정된 `BaseEfficiency`)

**Interfaces:**
- 고용: `_stat: 36`(CrewCount), Flat, `_valuePerLevel: 1`, `_maxLevel: 1`, 다음 장은 앞 장 선행. 설명 "Hire 1 crew member" / "일꾼 1명 고용". 이름 "Crew I"~"Crew V" / "일꾼 I"~"일꾼 V".
- 도끼: `_stat: 37`(CrewEfficiency), Percent, 설명 "Crew work speed +N%" / "일꾼 작업 속도 +N%". 이름 "Crew Axe I"~"V" / "일꾼 도끼 I"~"V". 도끼 I은 고용 I 선행, 다음 단계는 앞 단계 선행.
- 시뮬레이터에 일꾼 모델 추가: 일꾼 1명 초당 넣는 목재 = 가방 ÷ (가방 채우는 시간 + 왕복 걷기 + 넣기 시간), 뿌리 회수 반영. 기준 플레이어(혼자, 스킬 뺌)와 비교.

- [ ] **Step 1: 시뮬레이터로 `BaseEfficiency`, 도끼 %, 고용·도끼 가격을 정한다.** 통과 조건: (a) 고용 5 + 도끼 V, 판 후반에서 일꾼 전체/기준 플레이어 = 0.9~1.1, (b) 1~4인 모두 "마지막 판 약 90%에서 목재 강화를 다 산다" 유지, (c) 일꾼 1명은 기준 플레이어보다 늘 느리다. 결과 표를 커밋 메시지에 적는다.
- [ ] **Step 2: 에셋 10개 + 카탈로그 + 번역 + 탭**
- [ ] **Step 3: `REROOT/Coop/Build Upgrade Panel` → `REROOT/Validate Upgrade Tree`** — Expected: 검사 통과, Crew 탭에 카드 10장
- [ ] **Step 4: 전체 테스트 통과, 콘솔 오류 없음**
- [ ] **Step 5: 커밋** `feat: 일꾼 탭(고용·일꾼 도끼)과 밸런스`

### Task 8: VARCO 일꾼 모델로 바꾸기

**Files:**
- 결과: `Assets/_Project/Art/Varco/Crew/`(깃 밖), 원본 `ArtSource/Crew/`
- Modify: `CrewWorkerPrefabBuilder.cs`(모델 경로를 VARCO 모델로) → 프리팹 다시 빌드

- [ ] **Step 1: VARCO 3D에 "REROOT Crew" 새 플로우를 만든다**(사용자의 다른 플로우는 건드리지 않는다). 이미지 노드 프롬프트는 설계 문서의 프롬프트 그대로. 이미지 결과를 사용자에게 보여 주고 고를 때까지 다시 뽑는다(결함은 그림을 고쳐 다시 뽑는다).
- [ ] **Step 2: 3D → 리깅(Humanoid)**, 내려받기.
- [ ] **Step 3: Blender**: 정점 합치기 → 줄이기(삼각형 5,000 이하, 실루엣 유지), 텍스처 1024 한 장, 루트 +90° X, FBX 내보내기.
- [ ] **Step 4: Unity**: Humanoid 아바타 설정, 대기·걷기·베기 클립이 몸에 맞는지(팔·다리 뚫림 없는지) 캡처로 확인, 도끼를 오른손 뼈에.
- [ ] **Step 5: 프리팹 다시 빌드, 플레이 캡처**(일꾼 5명이 숲 가장자리에서 일하는 장면, fps 120 이상 확인)
- [ ] **Step 6: 커밋**(코드·프리팹만) `feat: 일꾼을 VARCO 치비 나무꾼 모델로`

### Task 9: 문서와 마지막 확인

**Files:**
- Modify: `Docs/ARCHITECTURE.md`(일꾼 클래스 표, `ICrewRoster`, `CrewDirector`, 프리팹, 새 스탯·탭), `Docs/GAME_DESIGN.md`(일꾼 탭·동작·공유 강화), `CLAUDE.md`(표에 일꾼 줄: `CrewDirector`/`ICrewRoster`/`CrewWorker`, 일꾼 수 = `CrewCount` 스탯)

- [ ] **Step 1: 문서 고치기**(실제 이름 확인)
- [ ] **Step 2: 마지막 플레이 확인**(사용자에게 알리고, 세이브 백업 후): Review Focus 1~5를 눈으로 확인(1: 일꾼이 가는 나무를 먼저 베기, 2: 뿌리 회수 강화 상태, 3: 개발 메뉴로 숲 정화 뒤 고용, 5: `WoodToGrinder` 있는 세이브). 끝나면 세이브 복구.
- [ ] **Step 3: 커밋** `doc: 일꾼(Crew) 반영`
