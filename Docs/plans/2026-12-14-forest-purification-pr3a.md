# 숲 정화 PR 3a: 다 베면 안개가 걷히고 세계수를 베어 엔딩 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 세계수는 100만 번째 나무다(숲 나무 999,999 + 세계수 1, 사용자 결정). 숲 나무를 다 베면(엔딩 대신) 판이 "다 벴음(Cleared)"이 되어 보라 안개가 걷히고 북쪽 벽 가운데가 열린다. 모두가 세계수를 (접속 인원 × 10)번 치면 쓰러져 엔딩(Ended) 창이 뜬다. 세계수 구역 안에서는 강화·스킬이 하나도 적용되지 않는다.

**범위:** 설계 3번(엔딩 연출) 중 1·2단계와 세이브. 까매짐·연출 카메라·심는 동작·싹·초록 물결(3~5단계)은 **PR 3b**. 이 PR에서는 세계수가 쓰러지면 바로 지금의 엔딩(창 + 숲 즉시 정화)으로 간다.

**Architecture:** 판 규칙은 순수 클래스 `CoopRunLedger`(새 단계 `Cleared`), 세계수 맞은 횟수는 순수 클래스 `WorldTreeHitLedger`(테스트). 네트워크는 씬 NetworkObject `WorldTreeSync`(서버가 횟수를 세고 맞을 때 흔들림을 모두에게 RPC). 강화 없는 구역은 서버가 `CheckSeconds`마다 플레이어 위치를 보고 `CoopPlayer`의 NetworkVariable로 알린다. 문(벽 가운데)·땅·울타리는 `WorldTreeView`가 들고 `WorldTreePresenter`가 판 상태로 연다.

**Tech Stack:** Unity 6000.3, Netcode for GameObjects, VContainer, R3, DOTween, EditMode 테스트(NUnit).

**Spec:** `Docs/specs/2026-12-11-forest-purification-design.md` (3. 엔딩 연출, 내가 정한 것)

## Global Constraints

- Update/ITickable 금지(R3 `Observable.Interval`, DOTween). 수치는 SO(`WorldTreeSettings`). 실행 중 SO 값 안 바꿈.
- 호스트 권한: 맞은 횟수·쓰러짐·판 상태는 서버만 정한다. 클라이언트는 요청만.
- `CoopRunState`는 숫자로 저장·동기화되므로 새 값은 **맨 뒤**에 붙인다.
- 화면 글자는 영어 + `LocalizationTable_01_Default` 한국어.
- 이름 규칙, 파일 이름 = 타입 이름, 주석 한국어. 커밋 `feat:`/`fix:`/`doc:` 한국어 + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. `ProjectSettings`·`Packages/`·`Assets/DefaultNetworkPrefabs.asset` 커밋 안 함.
- 숲 전체가 보일 때 120fps 이상.

## Review Focus

1. Cleared 상태로 저장된 세이브를 다시 열면 안개 없이 문이 열린 채 세계수를 기다린다(엔딩 창은 안 뜸) → Task 1: `RestoredState`, `CoopWorldData.IsCleared`.
2. 세계수를 치는 도중 누가 나가면 필요한 횟수가 줄어 그 순간 쓰러질 수 있다(설계대로) → Task 4 테스트: 인원이 줄면 다음 타격에서 쓰러짐.
3. 강화 없는 구역 안에서 번개·도끼 던지기·파편이 절대 나가지 않는다 → Task 3: `FirstPersonAttack` 구역 분기에서 스킬 호출 안 함.
4. 엔딩 창은 Cleared → Ended에서만 뜬다(Playing → Cleared에서는 안 뜸) → Task 1 `EndingPresenterTests`.
5. Cleared에서 환생·나무 세기가 일어나지 않는다 → Task 1 `CoopRunLedgerTests`.

---

### Task 1: 판 단계 `Cleared`와 세이브

**Files:**
- Modify: `Scripts/Data/CoopSettings.cs` (`int ForestTreeCount => _treeGoal - 1`: 세계수 1그루 몫을 뺀 숲 나무 수), `Scripts/Tree/Forest.cs:30`(`ForestGrid`에 `ForestTreeCount`), `Scripts/Core/Interfaces/IForest.cs:11` 주석, `Data/Coop/CoopSettings_01_Default.asset` `_forestLayoutVersion` 1 → 2(숲 그루 수가 바뀌어 지금 세이브의 숲은 새로 깔림, 돈·강화는 그대로)
- Modify: `Scripts/Coop/CoopRunState.cs` (맨 뒤 `Cleared`, 주석: 100만 그루를 다 벴고 세계수를 기다림)
- Modify: `Scripts/Coop/CoopRunLedger.cs` (`TryEnd(int,int)` → `TryClear(int _felled, int _forestTrees)`: Playing → Cleared; 새 `bool TryEnd()`: Cleared → Ended, 처음만 true, 세계수 몫으로 `TreesFelled` +1 → HUD가 1,000,000 / 1,000,000)
- Modify: `Scripts/Coop/CoopRunSync.cs` (`HandleTreeFelled`: `TryClear(_forest.FelledCount, _coopSettings.ForestTreeCount)`; `RestoredState`: `HasSeenEnding ? Ended : IsCleared ? Cleared : IsRerooting ? Rerooting : Playing`; 새 `public void ServerEnd()`: `TryEnd()`면 `_endingPlaySeconds = CurrentPlaySeconds`, `WriteLedger()`)
- Modify: `Scripts/Core/Save/CoopWorldData.cs` (`bool IsCleared`, `Clone`·`From`에 포함), `Scripts/Coop/CoopWorldSaver.cs` (`IsCleared = State == Cleared`)
- Modify: `Scripts/Coop/EndingPresenter.cs` (`Previous == Cleared && Current == Ended`)
- Modify: `Scripts/Coop/WorldTreePresenter.cs` (안개는 `Playing`·`Rerooting`일 때만 보임)
- Test: `CoopRunLedgerTests`, `CoopWorldDataTests`, `EndingPresenterTests`, `WorldTreePresenterTests`

**Interfaces:**
- Produces: `CoopRunState.Cleared`, `CoopRunLedger.TryClear(int,int)`, `CoopRunLedger.TryEnd()`, `CoopRunSync.ServerEnd()`, `CoopWorldData.IsCleared`.

- [ ] **Step 1: 실패하는 테스트**

```csharp
// CoopRunLedgerTests
TryClear_AtGoal_GoesCleared()          // Playing, TryClear(1000,1000) → true, State Cleared
TryClear_Twice_TrueOnce()
TryEnd_FromCleared_GoesEnded()         // TryClear 뒤 TryEnd() → true, Ended; 다시 → false
TryEnd_CountsWorldTree()           // TryEnd() 뒤 TreesFelled +1
TryEnd_FromPlaying_False()
CountFelled_InCleared_DoesNotCount()
TryReroot_InCleared_False()
Restore_Cleared_KeepsCleared()
// CoopWorldDataTests
Clone_CopiesIsCleared()
// CoopSettingsTests(없으면 만든다)
ForestTreeCount_IsGoalMinusWorldTree()  // 기본 에셋: 999,999
// EndingPresenterTests
PlayingToCleared_DoesNotShow()
ClearedToEnded_Shows()
// WorldTreePresenterTests
Cleared_HidesMist()
```

기존 `TryEnd(int,int)`를 쓰던 테스트는 `TryClear`로 바꾸고, Playing → Ended로 창이 뜨던 테스트는 Cleared → Ended로 바꾼다.

- [ ] **Step 2:** 실행. Expected: 컴파일 실패(`Cleared`, `TryClear` 없음).
- [ ] **Step 3:** 구현.
- [ ] **Step 4:** 실행. Expected: 전체 PASS.
- [ ] **Step 5:** 커밋 `feat: 다 베면 엔딩 대신 세계수를 기다리는 단계(Cleared) 추가`

### Task 2: 안개 속 보이지 않는 벽 열기·세계수 땅·둘레 벽

> **사용자 결정(2026-12-14):** 보이는 문·울타리 없이 짙은 안개로만 막는다. 북쪽 벽 가운데(320m)는 안개 속 보이지 않는 벽(`Wall_North_Mist`), 세계수 둘레도 보이지 않는 벽(`Zone/Barrier_*`). 안개 알파 0.55 → 0.75.

**Files:**
- Modify: `Scripts/Coop/WorldTreeView.cs` (`[SerializeField] Collider _gate; Collider _trunk;` 추가, `void SetGateOpen(bool)` = `_gate.enabled = !open`, `Collider Trunk`)
- Modify: `Scripts/Coop/WorldTreePresenter.cs` (판 상태가 `Cleared`·`Ended`면 문 열기, 땅에 정화 복제본 끼우기)
- Modify: `Scripts/Data/WorldTreeSettings.cs` (`GateWidth` 40m, `TrunkRadius` 40m)
- Modify: `Scenes/CoopScene.unity`
  - `ForestBoundary/Wall_North`를 `Wall_North_West`·`Wall_North_Gate`(가운데 폭 `GateWidth`)·`Wall_North_East` 셋으로 나눔. `Gate`는 `WorldTreeView._gate`.
  - `WorldTree/Ground`: 반지름 = 안개 반지름 + 10m인 원판(Cylinder, 높이 0.02, 콜라이더 있음), 재질 `M_Ground_01_ForestFloor`(정화 복제본은 바닥과 같은 것을 쓰므로 바닥 세기도 같다).
  - `WorldTree/Fence`: 원 둘레 박스 콜라이더 32개(안개 반지름, 높이 30m), 남쪽(숲 쪽) 문 폭만큼 비움.
  - `WorldTree/Model`에 몸통 콜라이더(CapsuleCollider, 반지름 `TrunkRadius`, 높이 300m) = `WorldTreeView._trunk`.
- Test: `WorldTreePresenterTests`

- [ ] **Step 1: 실패하는 테스트** (테스트 뷰에 문·몸통 박스 콜라이더 추가)

```csharp
Playing_GateClosed()   // _gate.enabled == true
Cleared_GateOpen()     // StateValue = Cleared → _gate.enabled == false
Ended_GateOpen()
```

- [ ] **Step 2:** 실행. Expected: 컴파일 실패(`SetGateOpen` 없음).
- [ ] **Step 3:** 구현 + 씬 배치(RunCommand, 씬 저장).
- [ ] **Step 4:** 실행. Expected: 전체 PASS, 콘솔 오류 0.
- [ ] **Step 5:** 커밋 `feat: 다 베면 북쪽 벽 가운데가 열리고 세계수 땅·울타리 추가`

### Task 3: 강화 없는 세계수 구역

**Files:**
- Create: `Scripts/Coop/WorldTreeZone.cs` (순수: `static bool IsInside(Vector3 _player, Vector3 _tree, float _mistRadius)` = 수평 거리 < 안개 반지름)
- Create: `Scripts/Coop/WorldTreeZoneWatcher.cs` (서버 엔트리 포인트: `CheckSeconds`마다 접속한 플레이어마다 `CoopPlayer.ServerSetPlainZone(IsInside(...))`)
- Modify: `Scripts/Coop/CoopPlayer.cs` (`NetworkVariable<bool> _isInPlainZone`(서버 쓰기), `bool IsInPlainZone`, `public void ServerSetPlainZone(bool)`; `AttacksPerSecond` = 구역 안이면 기본값(`PlayerStatsData` 기본 공격 속도), 밖이면 지금처럼)
- Modify: `Scripts/Coop/FirstPersonAttack.cs` (`HitServerRpc`: `_player.IsInPlainZone`이면 사거리·범위 = 기본값(`_data.AttackReach`, `_data.AttackRadius`), 숲 나무·`IDamageable`·스킬은 건너뛰고 Task 4의 세계수 타격만 한다)
- Test: `Scripts/Editor/Tests/WorldTreeZoneTests.cs`

**Interfaces:**
- Produces: `WorldTreeZone.IsInside`, `CoopPlayer.IsInPlainZone`, `CoopPlayer.ServerSetPlainZone(bool)`.

- [ ] **Step 1: 실패하는 테스트**

```csharp
IsInside_NearTree_True()        // tree (0,0,1412.5), player (0,0,1300), r 150
IsInside_ForestEdge_False()     // player (0,0,1250)
IsInside_IgnoresHeight_True()   // player (0,80,1300)
```

- [ ] **Step 2:** 실행. Expected: 컴파일 실패.
- [ ] **Step 3:** 구현(`CoopPlayer`·`FirstPersonAttack`은 네트워크라 EditMode 테스트 없음; 계산만 순수 클래스).
- [ ] **Step 4:** 실행. Expected: 전체 PASS.
- [ ] **Step 5:** 커밋 `feat: 세계수 구역 안에서는 강화·스킬 없이 기본 도끼로`

### Task 4: 세계수 베기와 엔딩

**Files:**
- Create: `Scripts/Coop/WorldTreeHitLedger.cs` (순수: `int Hits`, `ulong LastHitter`, `bool Hit(ulong _attacker, int _players, int _hitsPerPlayer)` → 맞은 횟수 +1, `Hits >= max(1, players) × hitsPerPlayer`이면 처음 한 번만 true(쓰러짐); `Reset()`)
- Create: `Scripts/Coop/WorldTreeSync.cs` (씬 `NetworkBehaviour`: `[Inject] Construct(ICoopRun, CoopRunSync, WorldTreeSettings, WorldTreeView)`; `public bool ServerTryHit(ulong _attacker, Vector3 _eye, float _reach)`: 판이 Cleared이고 눈에서 몸통까지 수평 거리 ≤ 사거리 + `TrunkRadius`면 `Hit(...)`, 맞으면 `HitRpc`(모두에게: 모델 DOTween 흔들림 + `IAudioService.PlaySfxAt` 기존 나무 타격 소리), 쓰러지면 `CoopRunSync.ServerEnd()`. 맞은 횟수는 세이브하지 않음(다시 열면 처음부터, 설계대로))
- Modify: `Scripts/Data/WorldTreeSettings.cs` (`HitsPerPlayer` 10)
- Modify: `Scripts/Coop/FirstPersonAttack.cs` (구역 안 분기에서 `_worldTree.ServerTryHit(OwnerClientId, _eyePosition, 기본 사거리)`)
- Modify: `Scripts/Coop/CoopLifetimeScope.cs` (`_worldTreeSync` 직렬화 필드, `RegisterComponent(_worldTreeSync)`, `CoopRunSync` 자신 등록(`.AsSelf()`)이 없으면 추가)
- Modify: `Scenes/CoopScene.unity` (`WorldTree`에 `NetworkObject` + `WorldTreeSync`)
- Modify: `Docs/ARCHITECTURE.md`, `Docs/GAME_DESIGN.md` (엔딩 흐름, 세계수 구역, 세이브 `IsCleared`), `CLAUDE.md` 표의 REROOT 줄(트리 목표 → Cleared → 세계수 → Ended)
- Test: `Scripts/Editor/Tests/WorldTreeHitLedgerTests.cs`

- [ ] **Step 1: 실패하는 테스트**

```csharp
Hit_FellsAtPlayersTimesPerPlayer()   // 2명 × 10: 19번째 false, 20번째 true
Hit_TrueOnlyOnce()                   // 21번째 false
Hit_RemembersLastHitter()            // 마지막 친 사람 id
Hit_PlayerLeaves_FellsSooner()       // 2명으로 15번 친 뒤 1명이면 다음 타격 true
Hit_ZeroPlayers_CountsAsOne()        // 0명 × 10 = 10번
Reset_ClearsHits()
```

- [ ] **Step 2:** 실행. Expected: 컴파일 실패.
- [ ] **Step 3:** 구현 + 씬(NetworkObject는 NGO 씬 관리가 맞춰 줌, 등록 불필요).
- [ ] **Step 4:** 실행 + 콘솔 오류 0. Expected: 전체 PASS.
- [ ] **Step 5:** 커밋 `feat: 세계수를 인원 × 10번 치면 쓰러져 엔딩` → `doc: 세계수 베기와 엔딩 흐름 반영`
- [ ] **Step 6: 개발용 컨텍스트 메뉴(사용자 결정)** — `CoopRunSync`에 `#if UNITY_EDITOR` `[ContextMenu("Dev/Clear Forest (Cleared)")]`: 플레이 중 호스트에서 인스펙터 컴포넌트 우클릭 → 판을 바로 Cleared로(숲 나무를 실제로 쓰러뜨리지는 않음, 판 상태만). 빌드에는 들어가지 않는다. 커밋 `feat: 개발용 숲 다 벤 상태 메뉴`
- [ ] **Step 7:** 사용자 플레이 확인 요청(메뉴로 Cleared → 안개 걷힘·문 열림 → 세계수 베기 → 엔딩 창).

## PR 3b(다음, 여기서 하지 않음)

세계수가 쓰러지면 모든 화면 까매짐 → 분쇄기 옆 연출 카메라 → 심는 사람(마지막에 친 사람) 걸어와 쪼그려 심기(새 애니메이션), 나머지 지켜봄 → 싹 → 초록 원(`ForestPurifier.SetRingRadius`)이 숲 끝까지 → 엔딩 창. 연출 중 이동·도끼질 막기.
