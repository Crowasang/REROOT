# 유물 나무(환생 대신) 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 환생(REROOT)을 없애고, 숲 속 몇 그루의 빛나는 유물 나무를 베면 팀이 씨앗을 받게 한다.

**Architecture:** 유물 자리는 숲 시드와 `RelicSettings`만으로 계산하는 순수 클래스(`RelicLayout`)가 정한다. `Forest`가 그 자리를 알고(`IsRelic`, 체력 배율), 쓰러짐은 지금 숲 동기화·세이브(쓰러짐 비트)를 그대로 탄다. 서버는 유물이 쓰러지면 씨앗을 주고, 모든 컴퓨터는 자기 숲의 쓰러짐 이벤트로 알림·HUD를 보여 준다. 환생 흐름(REROOT 카드·화면·Rerooting 상태)은 걷어낸다.

**Tech Stack:** Unity 6000.3 URP, Netcode for GameObjects, VContainer, R3, UniTask, DOTween, NUnit EditMode.

**Spec:** `Docs/specs/2026-12-18-relic-trees-design.md`

## Global Constraints

- 코드 주석·커밋·문서는 한국어. 커밋은 `feat:`/`fix:`/`doc:` + 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. 문서는 따로 `doc:` 커밋.
- `Update`/`FixedUpdate`/`LateUpdate`/`ITickable` 금지. R3·UniTask·DOTween. 싱글턴·`FindObjectOfType` 금지, VContainer 주입.
- 숫자는 SO(`Data/`)에. 실행 중 SO 값 바꾸지 않기.
- 화면 글은 영어로 쓰고 `LocalizationTable_01_Default`에 한국어. 화폐는 "gold"/"골드".
- 숲 스포너를 새로 만들지 않는다(`Forest`·`TreeSpawner`·`ForestInstanceRenderer`를 늘린다).
- 새 `StatType`은 만들지 않는다(치명타는 기존 `CritChance`·`CritMultiplier`).
- 120fps 유지: 빛기둥은 유물 수만큼(≤ 20개), 매 프레임 일 없음.
- 커밋에서 빼기: `ProjectSettings`, `Packages/manifest.json`, `Packages/packages-lock.json`, `Art/Varco/`, `Assets/_Recovery/`.
- 테스트 실행: Unity 에디터 EditMode 전체(TestRunnerApi). 지금 781개 통과.

## Review Focus

1. 옛 세이브(환생 횟수·`IsRerooting = true`·배치 버전 2)를 열면 → 숲은 새 배치로 시작, 상태는 Playing, 씨앗·강화는 그대로(작업 4 테스트).
2. 저장·스냅샷으로 맞춘 숲(`Restore`)에서 이미 쓰러진 유물은 → 씨앗을 다시 주지 않고 알림도 안 뜬다, 찾은 수에는 들어간다(작업 3 테스트).
3. 범위 공격으로 유물과 보통 나무가 한 번에 쓰러지면 → 유물 씨앗은 한 번만(작업 3 테스트).
4. 늦게 들어온 사람 → 씨앗 칸·찾은 수가 바로 맞고 첫 유물 안내는 안 뜬다(작업 6 테스트).
5. 유물 씨앗 합 ≠ 씨앗 강화 비용 합이 되게 에셋을 고치면 → 테스트가 깨진다(작업 1 테스트).

---

### Task 1: 유물 자리 계산과 설정

**Files:**
- Create: `Assets/_Project/Scripts/Data/RelicSettings.cs`, `Assets/_Project/Data/Coop/RelicSettings_01_Default.asset`
- Create: `Assets/_Project/Scripts/Tree/RelicLayout.cs`
- Modify: `Assets/_Project/Data/Coop/CoopSettings_01_Default.asset` (`_forestLayoutVersion: 2` → `3`)
- Test: `Assets/_Project/Scripts/Editor/Tests/RelicLayoutTests.cs`

**Interfaces:**
- Produces:
  - `RelicSettings : ScriptableObject` — `IReadOnlyList<RelicSettings.Entry> Relics`(`Entry`: `float Distance`, `int Seeds`), `int HpMultiplier`, `Color GlowColor`(HDR), `float BeamHeight`, `int TotalSeeds`
  - `static int[] RelicLayout.Compute(ForestGrid _grid, int _seed, RelicSettings _settings)` — 유물 i의 자리 번호(`Relics` 순서 그대로, 서로 다름, 모두 `_grid.Exists`). 설정이 null이거나 비면 빈 배열.

- [ ] **Step 1: 실패 테스트**
  - `Compute_SameSeed_SameSlots` — 같은 격자·시드면 결과가 같다.
  - `Compute_SlotsAreDistinctAndExist` — 서로 다르고 모두 `Exists`.
  - `Compute_SlotsNearTargetDistance` — 각 자리 `CellCenter` 길이가 목표 거리 ± 격자 간격 × 2 안(테스트 격자 2,000그루 안에 들어가는 거리로).
  - `Compute_NullOrEmptySettings_ReturnsEmpty`.
  - `DefaultAsset_SeedsMatchSeedUpgradeCosts` — `RelicSettings_01_Default.TotalSeeds` = `UpgradeCatalog_02_Coop`의 `Currency == Seed` 강화 모든 단계 비용 합(지금 60). 실패 메시지에 두 값.
- [ ] **Step 2: 실행해 실패 확인** (컴파일 오류 = 타입 없음)
- [ ] **Step 3: 구현**
  - 각도 = `ForestPlacement.Hash(_seed, i, SALT_RELIC)`로 0~2π. 목표점 = (cosθ, sinθ) × 거리를 `_grid.Area` 안으로 줄인다. `_grid.QuerySlots`로 반지름을 넓혀 가며 `Exists`이고 아직 안 쓴 가장 가까운 칸.
  - 기본 에셋(시뮬레이터로 작업 7에서 다듬음): 12개, 거리 80·150·230·320·420·520·630·740·860·980·1100·1250m, 씨앗 2·2·3·3·4·4·5·5·6·7·8·11(합 60), `HpMultiplier` 30, `GlowColor` (1.6, 1.4, 0.5) HDR, `BeamHeight` 60.
  - 배치 버전 3: 옛 세이브 숲은 새로 시작(골드·강화·씨앗 유지 — 지금 규칙).
- [ ] **Step 4: 통과 확인, 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 유물 나무 자리 계산과 설정`

### Task 2: 숲이 유물을 안다 (체력·일꾼 제외)

**Files:**
- Modify: `Scripts/Core/Interfaces/IForest.cs`, `Scripts/Tree/Forest.cs`, `Scripts/Tree/TreeSpawner.cs:191`, `Scripts/Coop/Crew/CrewTreeFinder.cs`, `Scripts/Coop/CoopLifetimeScope.cs`(`[SerializeField] RelicSettings _relicSettings` + `RegisterInstance`), `Scenes/CoopScene.unity`(필드 연결)
- Modify(테스트 도우미): `Editor/Tests/TestForests.cs`(`RelicSettings _relics = null` 인자), `Editor/Tests/FakeForest.cs`
- Test: `Editor/Tests/ForestTests.cs`, 새 `Editor/Tests/CrewTreeFinderTests.cs`(없으면 만든다)

**Interfaces:**
- Consumes: `RelicLayout.Compute`, `RelicSettings`
- Produces (`IForest`에 추가):
  - `IReadOnlyList<int> RelicSlots { get; }` — 이번 숲의 유물 자리(설정 순서)
  - `bool IsRelic(int _index)`
  - `int RelicSeedsOf(int _index)` — 유물이 아니면 0
  - `int MaxHpOf(int _index)` — `MaxHpFor(PlacementOf(i))`, 유물이면 × `HpMultiplier`
- `Forest(CoopSettings _settings, RelicSettings _relics)` — `_relics`가 null이면 유물 없음. `Spawn`·`Restore`에서 유물 자리를 다시 계산.

- [ ] **Step 1: 실패 테스트**
  - `Relic_HasMultipliedHp` — 유물 자리 `MaxHpOf` = 보통 체력 × 배율, 같은 체력만큼 쳐도 안 쓰러지고 배율만큼 쳐야 쓰러진다(`Hit`).
  - `NonRelic_MaxHpOf_EqualsMaxHpFor`.
  - `RelicSeedsOf_MatchesSettingsOrder`, `RelicSeedsOf_NonRelic_IsZero`.
  - `Restore_RecomputesRelicSlots` — 다른 시드로 Restore하면 자리가 그 시드 기준.
  - `CrewTreeFinder_SkipsRelicTrees` — 일꾼 바로 옆이 유물이면 그 나무를 고르지 않는다.
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — `Forest.Hit`과 `TreeSpawner`가 `MaxHpOf(index)`를 쓴다. `CrewTreeFinder`는 `QueryStanding` 결과에서 `IsRelic`을 뺀다. 씬의 `CoopLifetimeScope`에 에셋 연결(에디터 스크립트로, 씬 YAML 직접 고쳐도 됨).
- [ ] **Step 4: 통과 확인, 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 숲이 유물 나무 자리·체력을 알고 일꾼은 유물을 건너뛴다`

### Task 3: 찾은 유물 세기와 씨앗 주기

**Files:**
- Create: `Scripts/Coop/IRelics.cs`, `Scripts/Coop/RelicTracker.cs`(순수, `IDisposable`), `Scripts/Coop/RelicFound.cs`(readonly struct), `Scripts/Coop/RelicSeedRewarder.cs`(서버 진입점)
- Modify: `Scripts/Coop/CoopLifetimeScope.cs`
- Test: `Editor/Tests/RelicTrackerTests.cs`

**Interfaces:**
- Consumes: `IForest.IsRelic/RelicSeedsOf/RelicSlots/OnTreeFelled/OnSpawned/IsStanding`
- Produces:
  - `IRelics`: `ReadOnlyReactiveProperty<int> Found`, `int Total`, `Observable<RelicFound> OnFound`
  - `RelicFound(int Index, int Seeds, Vector3 Position, bool IsFirst)` — `IsFirst` = 이번으로 찾은 수가 1이 됨
  - `RelicSeedRewarder(NetworkForest, IForest, IWallet)` — `NetworkForest.OnTreeFelledOnServer`가 유물이면 `IWallet.AddSeeds(RelicSeedsOf)`

- [ ] **Step 1: 실패 테스트** (`TestForests` + 테스트용 `RelicSettings`)
  - `Felled_Relic_IncrementsFound_AndRaisesOnFound` — 씨앗·위치가 맞다.
  - `Felled_NonRelic_DoesNothing`.
  - `FirstRelic_IsFirstTrue_SecondFalse`.
  - `Restore_WithFelledRelic_CountsButNoEvent` — 유물이 쓰러진 비트로 Restore → `Found` 1, `OnFound` 안 옴(Review Focus 2).
  - `AreaHit_FellsRelicAndOthers_OneEventOnly` — 유물 포함 여러 그루를 한 번에 쓰러뜨려도 유물 이벤트 1번(Review Focus 3).
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — 찾은 수는 저장하지 않고 `OnSpawned` 때 `RelicSlots` 중 쓰러진 것을 다시 센다. 등록: `RelicTracker`는 `IRelics` 싱글턴, `RelicSeedRewarder`는 진입점(서버일 때만 구독).
- [ ] **Step 4: 통과 확인, 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 유물 나무를 베면 팀 씨앗을 준다`

### Task 4: 환생 걷어내기와 씨앗 강화 정리

**Files:**
- Modify: `Coop/ICoopRun.cs`, `Coop/CoopRunSync.cs`, `Coop/CoopRunLedger.cs`, `Coop/CoopRunState.cs`(주석만, `Rerooting` 값은 세이브 호환으로 남김), `Coop/CoopWorldSaver.cs`, `Core/Save/CoopWorldData.cs`, `Coop/CoopUpgradePresenter.cs`, `UI/CoopUpgradePanel.cs`, `UI/Views/ICoopUpgradeView.cs`, `Editor/CoopUpgradePanelBuilder.cs`, `Coop/EndingPresenter.cs`, `UI/EndingPanel.cs`, `UI/Views/IEndingView.cs`, `Editor/EndingPanelBuilder.cs`, `Data/UpgradeData.cs`, `Upgrade/UpgradeNodeStateResolver.cs`, `UI/UpgradeNodeView.cs`, `Editor/UpgradeTreeValidatorMenu.cs`, `Coop/CoopLifetimeScope.cs`, `Data/Localization/LocalizationTable_01_Default.asset`
- Delete: `Coop/RerootPresenter.cs`, `UI/RerootPanel.cs`, `UI/Views/IRerootView.cs`, `Editor/RerootPanelBuilder.cs`, `Upgrade/SeedUpgradeProgress.cs`(마지막 숲 잠금 전용이면), 씬의 RerootPanel 오브젝트와 프리팹, 관련 테스트(`RerootPresenterTests.cs`, `FakeRerootView.cs`)
- Modify 에셋: `Seed/SeedUpgrade_13_HeadStart1`, `_14_HeadStart2`, `_22_ChainReaction1`, `_23_ChainReaction2`, `_24_StormFront`
- Test: `CoopRunLedgerTests.cs`, `CoopRunStatesTests.cs`, `CoopWorldDataTests.cs`, `CoopUpgradePresenterTests.cs`, `UpgradeNodeStateResolverTests.cs`, `EndingPresenterTests.cs`, `FakeCoopRun.cs`

**Interfaces:**
- Consumes: `IRelics.Found`
- Produces:
  - `ICoopRun`에서 뺌: `PrestigeCount`, `RerootCost`, `SeedsPreview`, `LastSeedsGained`, `IsFinalForest`, `RequestReroot()`, `RequestStartRun()`
  - `UpgradeData.RequiredRelics`(필드 `_requiredRelics`, `[FormerlySerializedAs("_requiredPrestiges")]`)
  - `UpgradeNodeStateResolver.Resolve(IUpgradeService, UpgradeData, long _balance, int _relicsFound)`
  - `IEndingView.SetStats(double _playSeconds)`

- [ ] **Step 1: 실패 테스트 먼저 고치기/쓰기**
  - `Restore_OldRerootingSave_IsPlaying` — `IsRerooting = true`인 세이브 → 상태 Playing(Review Focus 1).
  - `Resolve_RelicGate_LockedUntilFound` — `RequiredRelics` 4, 찾은 3 → 잠김, 4 → 열림.
  - `Ending_ShowsPlayTimeOnly`.
  - 환생 관련 테스트는 지운다(Ledger의 TryReroot/TryStart, 마지막 숲, RerootPresenter).
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현**
  - `CoopRunSync`에서 REROOT 요청·초기화 흐름과 마지막 숲 계산을 지운다. 그 흐름만 쓰던 다른 클래스의 초기화 메서드(`ServerClear` 등)는 다른 호출이 없으면 함께 지운다.
  - Tab 강화창 REROOT 카드를 빼고(빌더 고친 뒤 `REROOT/Coop/Build Upgrade Panel`), 씬에서 RerootPanel을 지운다.
  - 세이브: `PrestigeCount`·`IsRerooting`은 읽기만 하고 새로 쓰지 않는다.
  - 씨앗 강화 에셋: HeadStart I → `CritChance` Flat 0.1, 설명 "+10% critical chance", 이름 "Sharp Roots I"; HeadStart II → `CritMultiplier` Flat 1(= 기본 2의 +50%), 설명 "+50% critical damage", 이름 "Sharp Roots II"; 아이콘은 골드 KeenEdge·BrutalEdge 아이콘. `RequiredRelics`: 폭풍 전선 4, 연쇄 반응 I 6, II 8(작업 7에서 다듬음).
  - 번역: "Sharp Roots I/II" → "날카로운 뿌리 I/II", "Needs {0} relics" → "유물 {0}개 필요". 안 쓰는 환생 글은 지운다.
  - `REROOT/Validate Upgrade Tree` 통과.
- [ ] **Step 4: 통과 확인, 전체 테스트 통과, 콘솔 오류 없음**
- [ ] **Step 5: 커밋** `feat: 환생을 걷어내고 씨앗 강화 조건을 유물 수로`

### Task 5: 유물 나무 빛과 빛기둥

**Files:**
- Modify: `Art/Shaders/PurifyLitInput.hlsl`, `Art/Shaders/PurifyForwardPass.hlsl`, `Art/Shaders/Shader_01_Purify.shader`(`_RelicGlow` half4, `color.rgb += _RelicGlow.rgb * _RelicGlow.a`, 맞음 번쩍임 뒤)
- Modify: `Tree/TreeView.cs`(`SetRelicGlow(Color _glow, bool _on)`, 기존 tint 블록에 같이), `Tree/TreeSpawner.cs`(Bind 때 `IsRelic`이면 켬, 풀로 돌아갈 때 끔)
- Create: `Scripts/Coop/RelicBeamPresenter.cs`(진입점), `Scripts/Editor/RelicBeamBuilder.cs`(`REROOT/Coop/Build Relic Beam` → `Prefabs/Coop/RelicBeam.prefab`, 더하기 HDR 재질, 안개 끔)
- Test: `Editor/Tests/RelicBeamPlanTests.cs` — 순수 `RelicBeamPlan.StandingRelics(IForest)`(서 있는 유물 자리 목록)

**Interfaces:**
- Consumes: `IForest.RelicSlots/IsStanding/PlacementOf/OnTreeFelled/OnSpawned`, `RelicSettings.GlowColor/BeamHeight`

- [ ] **Step 1: 실패 테스트** — `StandingRelics_ExcludesFelled`, `StandingRelics_AfterRestore_Recomputed`.
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — 빛기둥은 숲이 깔릴 때 유물 수만큼 한 번 만들고 쓰러지면 끈다(새로 만들지 않음). 플레이 모드 캡처로 가까이·멀리(안개 너머)에서 보이는지 확인, FPS 확인.
- [ ] **Step 4: 통과 확인, 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 유물 나무가 빛나고 빛기둥이 안개 위로 보인다`

### Task 6: 씨앗 얻을 때 보여 주기 (HUD·강화창)

**Files:**
- Create: `UI/Views/IRelicHudView.cs`, `UI/RelicHudView.cs`, `Coop/RelicHudPresenter.cs`(진입점), `Editor/RelicHudBuilder.cs`(`REROOT/Coop/Build Relic Hud`: CoopHud 아래 씨앗 칸(골드 옆)·가운데 알림·첫 안내)
- Modify: `UI/Views/ICoopUpgradeView.cs`, `UI/CoopUpgradePanel.cs`, `Coop/CoopUpgradePresenter.cs`, `Editor/CoopUpgradePanelBuilder.cs`(씨앗 탭 빈 안내 글·탭 점), 번역표
- Test: `Editor/Tests/RelicHudPresenterTests.cs`, `CoopUpgradePresenterTests.cs`

**Interfaces:**
- Consumes: `IRelics.OnFound/Found`, `ITeamMoney.Seeds`
- Produces:
  - `IRelicHudView`: `void SetSeeds(int _seeds, bool _isVisible)`, `void ShowFound(int _seeds)`, `void PlaySeedFly(int _icons)`, `void ShowFirstHint()`
  - `ICoopUpgradeView`: `void SetSeedEmptyHint(bool _isVisible)`, `void SetSeedTabBadge(bool _isVisible)`, `Observable<Unit> OnSeedTabOpened`

- [ ] **Step 1: 실패 테스트**
  - `SeedSlot_HiddenUntilSeedsOrRelic_ThenAlwaysVisible`.
  - `OnFound_ShowsToastAndFly`, `OnFound_First_ShowsHint`, `OnFound_NotFirst_NoHint`.
  - `LateJoin_WithSeeds_ShowsSlot_NoHint`(Review Focus 4).
  - `SeedTab_EmptyHint_WhenNoSeedsAndNoSeedUpgrades`, `SeedTabBadge_OnFound_ClearedWhenOpened`.
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — 글: "Relic found! +{0} seeds"(유물 발견! 씨앗 +{0}), "Press Tab: buy permanent upgrades with seeds in the Seeds tab"(Tab → 씨앗 탭에서 씨앗으로 영구 강화를 살 수 있어요), "Seeds are needed to upgrade. Find and cut a glowing relic tree"(씨앗을 얻어야 강화할 수 있어요. 빛나는 유물 나무를 찾아 베어 보세요). 알림 2.5초, 씨앗 날아가기는 DOTween(아이콘 5개 안팎). 빌더 실행 후 씬 저장.
- [ ] **Step 4: 통과 확인, 전체 테스트 통과**
- [ ] **Step 5: 커밋** `feat: 유물 발견 알림·씨앗 칸·씨앗 탭 안내`

### Task 7: 밸런스와 문서, 마지막 확인

**Files:**
- Modify: `ArtSource/Scripts/balance/balance_sim.py`(깃 밖: 환생 없는 한 판 + 유물 거리에서 씨앗, 씨앗 강화는 살 수 있을 때 바로)
- Modify(필요하면): `RelicSettings_01_Default.asset`, 씨앗 강화 `RequiredRelics`
- Modify 문서: `Docs/GAME_DESIGN.md`(환생·씨앗 줄 → 유물), `Docs/ARCHITECTURE.md`(RelicSettings·RelicLayout·IRelics·RelicTracker·RelicSeedRewarder·RelicBeamPresenter·RelicHudPresenter, REROOT 화면 삭제), `CLAUDE.md`(REROOT 행 → 유물 나무, 세이브 행의 prestige 문구)

- [ ] **Step 1: 시뮬레이터 고치고 돌리기** — 1~4명 엔딩 시간, 유물 사이 간격(다음 유물까지 걸리는 시간)이 판 내내 너무 길지 않은지. 씨앗 합 60은 유지(작업 1 테스트).
- [ ] **Step 2: 값 다듬고 전체 테스트·강화 트리 검사**
- [ ] **Step 3: 플레이 확인(사용자에게 미리 알림)** — 첫 유물: 빛기둥 → 베기 → 알림·씨앗 날아감·Tab 안내 → 씨앗 탭에서 구매. 옛 세이브 열기. 120fps.
- [ ] **Step 4: 커밋** `feat: 유물 거리·씨앗 다듬기`(값이 바뀐 경우), `doc: 유물 나무 반영`
