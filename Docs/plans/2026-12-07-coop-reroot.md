# 협동 환생·강화·스킬·운반 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 협동 1인칭에 돈으로 사는 팀 REROOT, 씨앗 영구 강화창, 쿼터뷰 강화 줄·스킬(두 번 치기·행운 수확·파편·번개·도끼 던지기), 분쇄기 넣기·갈기 나누기, 운반 드론, 목재 순간이동을 넣는다.

**Architecture:** 계산은 순수 클래스(EditMode 테스트), 동기화는 호스트 권한 씬 NetworkObject 하나씩. 강화는 지금 `UpgradeData`·`UpgradeService`·`StatService`·`TeamUpgradeSync`를 그대로 쓰고, 돈 강화(`UpgradeCurrency.Wood`)는 Tab 창, 씨앗 강화(`Seed`)는 새 REROOT 창에 나눠 그린다. 스킬은 서버의 휘두르기 판정 뒤에 `ISwingSkill`들이 이어서 돈다.

**Tech Stack:** Unity 6000.3, NGO(호스트 권한, 씬 관리), VContainer, R3, UniTask, DOTween, TextMeshPro, NUnit(EditMode)

**Spec:** `Docs/specs/2026-12-07-coop-reroot-design.md` (그 위의 큰 설계: `Docs/specs/2026-12-03-coop-first-person-redesign-design.md`, 분쇄기: `Docs/specs/2026-12-03-grinder-hopper-design.md`)

## Global Constraints

- `CLAUDE.md` 규칙 그대로: `Update`/`FixedUpdate`/`LateUpdate`/`ITickable` 금지(R3 `Observable.EveryUpdate()` + `.AddTo`, 서버 일은 `NetworkManager.NetworkTickSystem.Tick`), 싱글턴·`FindObjectOfType` 금지, VContainer 주입, `_camelCase`, 상수 `UPPER_SNAKE_CASE`, 비동기는 `Async` + `CancellationToken`.
- 숫자는 ScriptableObject(`CoopSettings`, 새 `RerootSettings`, `PlayerStatsData`, `UpgradeData`)에만 둔다. 실행 중에 SO 값을 바꾸지 않는다.
- 새 `StatType`은 **맨 뒤에 이 순서로** 붙인다(에셋이 번호로 저장): `FeedSpeed`, `HopperCapacity`, `HaulerCount`, `HaulerSpeed`, `HaulerTakeRatio`, `WarpUnlock`, `WarpCooldown`.
- 화면 글자는 영어로 쓰고 `LocalizationTable_01_Default`에 한국어를 넣는다(고정 글자 `LocalizedText`, 코드 글자 `ILocalizationService.Text/Format`). 한국어는 `\uXXXX` 이스케이프로 넣는다(지난번 표가 깨진 원인).
- 판정은 모두 서버. 참가자는 요청만 보낸다. REROOT·다음 판 시작은 **호스트만**.
- 자주 생기고 사라지는 것(드론, 날아가는 도끼, 번개 선)은 풀을 쓴다.
- 새 시스템을 만들지 않는다(규칙 1): 세이브·강화·스탯·풀·번역·접속은 있는 것을 쓴다. 이번엔 협동 세이브를 하지 않는다.
- 120fps: 매 프레임 할당 없음, 분쇄기 더미는 미리 놓은 오브젝트 켜고 끄기.
- 커밋·푸시·PR은 **사용자가 요청할 때만**. 각 Task 끝의 "확인"은 테스트·콘솔 확인이며 커밋하지 않는다.
- 시작 전: 지금 브랜치(`fix/title-play-button`)의 커밋 안 된 작업을 사용자가 정리한 뒤 `dev`에서 `feat/coop-reroot` 브랜치를 만든다.
- 씬을 고치기 전 `EditorApplication.isPlaying`이 false인지 확인한다. 플레이 모드 시험 전에는 사용자에게 먼저 알린다.
- 테스트 실행: Unity MCP `Unity_RunCommand`로 `TestRunnerApi` EditMode 전체 실행 → 실패 0, 그리고 `Unity_GetConsoleLogs` 에러 0.

## Review Focus

1. **참가자가 조작한 REROOT/시작 요청** → 서버가 보낸 사람이 호스트(`NetworkManager.ServerClientId`)가 아니면 무시한다. (Task 3 `CoopRunSync` RPC 검사 + Task 2 테스트로 상태 규칙 고정)
2. **REROOT를 빠르게 두 번 / REROOT 화면 중에 또 누름** → 한 번만 환생한다. (Task 2 `CoopRunLedger_TryReroot_WhileRerooting_Fails`)
3. **REROOT 화면 중 중간 참가** → 참가자도 REROOT 화면이 보이고, 다시 깐 숲 체력표를 받는다(`_snapshotSentTo`를 새 숲마다 비움). (Task 3)
4. **분쇄기가 꽉 참** → E·드론·순간이동이 넣지 못한 목재는 가방에 남고 사라지지 않는다. (Task 1 `GrinderHopper_Add_OverCapacity_ReturnsAccepted`)
5. **드론이 가는 중에 그 플레이어가 나감/가방이 빔** → 드론이 다른 대상을 고르거나 돌아온다(널 예외 없음). (Task 11 `HaulerTargeting_Pick_*`)

---

### Task 1: 분쇄기 넣기·갈기 나누기 + 새 수치 7개

**Files:**
- Create: `Assets/_Project/Scripts/Coop/GrinderHopper.cs`
- Modify: `Assets/_Project/Scripts/Core/Stats/StatType.cs`(맨 뒤 7개), `Assets/_Project/Scripts/Data/CoopSettings.cs`, `Assets/_Project/Scripts/Coop/GrinderMachine.cs`, `Assets/_Project/Scripts/Coop/IGrindZone.cs`, `Assets/_Project/Scripts/Coop/GrinderEffectView.cs`, `Assets/_Project/Scripts/Coop/CoopHudPresenter.cs`, `Assets/_Project/Scripts/UI/Views/ICoopHudView.cs`, `Assets/_Project/Scripts/UI/CoopHud.cs`
- Create: `Assets/_Project/Scripts/Coop/GrinderPileView.cs`(앞면 숫자 + 통나무 더미)
- Modify: `Assets/_Project/Scenes/CoopScene.unity`(분쇄기 3배 크기, 앞면 TMP, 더미 자리 40개), `Assets/_Project/Data/Coop/CoopSettings_01_Default.asset`, `LocalizationTable_01_Default.asset`
- Test: `Assets/_Project/Scripts/Editor/Tests/GrinderHopperTests.cs`

**Interfaces:**
- Produces: `GrinderHopper(int _capacity)`; `int Stored { get; }`; `int Capacity { get; }`; `int FreeSpace { get; }`; `void SetCapacity(int _capacity)`(줄어도 이미 든 양은 지우지 않는다); `int Add(int _amount)` → 실제로 넣은 양; `int Take(int _amount)` → 뺀 양; `void Clear()`.
- Produces: `IGrindZone`에 추가 — `ReadOnlyReactiveProperty<int> StoredView`, `ReadOnlyReactiveProperty<int> CapacityView`, `Vector3 DropPoint { get; }`(드론이 내려놓는 위치), `int ServerAdd(int _amount)`(서버 전용, 넣은 양), `void ServerClear()`.
- Produces: `CoopSettings.FeedWoodPerSecond`(기본 4), `GrindWoodPerSecond`(지금 값 그대로 = 갈기), `HopperCapacity`(기본 100).

- [ ] **Step 1: 실패하는 테스트 쓰기** — `GrinderHopperTests`:
  - `Add_UnderCapacity_StoresAll`: `new GrinderHopper(10).Add(4)` == 4, `Stored` == 4.
  - `Add_OverCapacity_ReturnsAccepted`: capacity 10, `Add(7)`, `Add(7)` == 3, `Stored` == 10, `FreeSpace` == 0.
  - `Add_NonPositive_ReturnsZero`: `Add(0)` == 0, `Add(-3)` == 0.
  - `Take_MoreThanStored_ReturnsStored`: Stored 5, `Take(8)` == 5, `Stored` == 0.
  - `SetCapacity_Smaller_KeepsStored`: Stored 10, `SetCapacity(4)` → `Stored` == 10, `FreeSpace` == 0, `Add(1)` == 0.
  - `Clear_EmptiesStored`.
- [ ] **Step 2: 실행해서 실패 확인** — 컴파일 에러(형식 없음).
- [ ] **Step 3: `GrinderHopper` 구현.**
- [ ] **Step 4: 테스트 통과 확인.**
- [ ] **Step 5: `StatType` 맨 뒤 7개 추가**(Global Constraints 순서, 각 줄 위에 한국어 주석). `CoopSettings`에 `_feedWoodPerSecond`, `_hopperCapacity`(Tooltip 한국어) 추가.
- [ ] **Step 6: `GrinderMachine` 바꾸기** — 서버 틱마다:
  1. 범위 안 E 누르는 사람마다 지금 `Grinder`(속도 = `Evaluate(FeedSpeed, FeedWoodPerSecond)`)로 넣을 양을 구하고, `min(그 양, hopper.FreeSpace)`만 `Backpack.ServerTake` → `hopper.Add`.
  2. 기계 하나짜리 `Grinder`(속도 = `Evaluate(GrindSpeed, GrindWoodPerSecond)`)로 `Tick(delta, hopper.Stored)` → `hopper.Take` → `IWallet.AddWood(갈린 양 × MoneyPerWood)`.
  3. `hopper.SetCapacity(Evaluate(HopperCapacity, HopperCapacity))`.
  - 동기화: `NetworkVariable<int> _stored`, `_capacity`(서버 쓰기) → `StoredView`·`CapacityView`. `_isGrinding` = 안에 목재가 있어 갈리는 중. 새 `_isFeeding` = 누가 넣는 중(연출용).
- [ ] **Step 7: `GrinderPileView`** — 분쇄기 자식. `[SerializeField] TMP_Text _countText`(앞면, 크게), `[SerializeField] GameObject[] _pileSlots`(위 투입구 먼저, 그다음 옆 순서로 미리 놓은 통나무 40개). `StoredView` 구독: 글자 = 양(`ShortNumber`), 켜는 칸 수 = `ceil(stored / capacity × 칸 수)`. 넣는 양이 늘면 새로 켜진 칸을 DOTween으로 위에서 떨어뜨린다. Update 없음.
- [ ] **Step 8: HUD** — 범위 안 안내를 "Hold E to feed"로 바꾸고, 꽉 차면 "Grinder full". 한국어 "E를 꾹 눌러 넣기", "분쇄기가 꽉 찼어요".
- [ ] **Step 9: 씬** — 분쇄기 모델 3배(트리거 반지름은 `GrindRange`를 3배 값으로 SO에서 맞춤), 앞면 TMP, 더미 자리 40개(목재 조각 메시 재사용, 콜라이더 없음). `Unity_Camera_Capture`로 확인.
- [ ] **Step 10: 확인** — EditMode 전체 통과, 콘솔 에러 0.

### Task 2: 환생 규칙(순수) + RerootSettings

**Files:**
- Create: `Assets/_Project/Scripts/Coop/CoopRunState.cs`(enum `Playing`, `Rerooting`), `Assets/_Project/Scripts/Coop/CoopRunLedger.cs`, `Assets/_Project/Scripts/Data/RerootSettings.cs`, `Assets/_Project/Data/Coop/RerootSettings_01_Default.asset`
- Test: `Assets/_Project/Scripts/Editor/Tests/CoopRunLedgerTests.cs`

**Interfaces:**
- Produces: `RerootSettings` — `BaseCost`(기본 5000), `CostGrowth`(1.6), `TreesPerSeed`(10).
- Produces: `CoopRunLedger(int _baseCost, float _costGrowth, int _treesPerSeed)`; `CoopRunState State`; `int PrestigeCount`; `int TreesFelled`; `int RerootCost`(= `round(base × growth^PrestigeCount)`); `int SeedsPreview`(= `TreesFelled / TreesPerSeed`, 내림, `TreesPerSeed` ≤ 0이면 0); `void CountFelled()`(Playing일 때만 +1); `bool TryReroot(int _money, out int _cost, out int _seeds)`(Playing이고 `_money ≥ RerootCost`일 때만 true → State = Rerooting, PrestigeCount+1, TreesFelled = 0; `_cost`·`_seeds`는 바뀌기 전 값); `bool TryStart()`(Rerooting일 때만 true → Playing); `void Restore(CoopRunState, int _prestige, int _trees)`(참가자 표시용).

- [ ] **Step 1: 실패하는 테스트** — `CoopRunLedgerTests`(ledger = `new CoopRunLedger(100, 2f, 10)`):
  - `RerootCost_GrowsWithPrestige`: 처음 100, 한 번 환생 뒤 200, 두 번 뒤 400.
  - `SeedsPreview_FloorsTreesPerSeed`: CountFelled 25번 → 2.
  - `TryReroot_NotEnoughMoney_Fails`: money 99 → false, State Playing, PrestigeCount 0.
  - `TryReroot_Enough_ReturnsCostAndSeeds`: CountFelled 30번, money 100 → true, cost 100, seeds 3, State Rerooting, TreesFelled 0, PrestigeCount 1.
  - `TryReroot_WhileRerooting_Fails`: 한 번 성공 뒤 money 1000 → false, PrestigeCount 1.
  - `CountFelled_WhileRerooting_Ignored`.
  - `TryStart_OnlyFromRerooting`: Playing에서 false, Rerooting에서 true → Playing.
  - `NoPrestigeCap`: 50번 환생해도 TryReroot가 돈만 있으면 true(비용은 int 범위에서 `int.MaxValue`로 자른다).
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현**(비용 계산은 예전 `PrestigeRule.RequiredWood`처럼 double로 계산 후 자르기).
- [ ] **Step 4: 통과 확인.**
- [ ] **Step 5: `RerootSettings` SO와 에셋 만들기**(Tooltip 한국어).

### Task 3: CoopRunSync(호스트 판 흐름) + 판 초기화

**Files:**
- Create: `Assets/_Project/Scripts/Coop/ICoopRun.cs`, `Assets/_Project/Scripts/Coop/CoopRunSync.cs`
- Modify: `Assets/_Project/Scripts/Coop/NetworkForest.cs`(`ServerRespawn`), `Assets/_Project/Scripts/Coop/IWoodChunkSpawner.cs`·`WoodChunkSpawner.cs`(`ServerClearAll`), `Assets/_Project/Scripts/Coop/ITeamMoney.cs`·`TeamMoneySync.cs`(`Seeds`), `Assets/_Project/Scripts/Coop/CoopPlayer.cs`(`ReturnToSpawnRpc`), `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs`, `Assets/_Project/Scenes/CoopScene.unity`(CoopRunSync 오브젝트 + NetworkObject)
- Test: 네트워크라 EditMode 테스트 없음(규칙은 Task 2에서 고정). Task 4·5 프레젠터 테스트가 `ICoopRun` 가짜를 쓴다.

**Interfaces:**
- Produces: `ICoopRun` —
  `ReadOnlyReactiveProperty<CoopRunState> State`, `ReadOnlyReactiveProperty<int> PrestigeCount`, `ReadOnlyReactiveProperty<int> RerootCost`, `ReadOnlyReactiveProperty<int> SeedsPreview`, `ReadOnlyReactiveProperty<int> LastSeedsGained`, `bool IsHost { get; }`, `void RequestReroot()`, `void RequestStartRun()`.
- Produces: `NetworkForest.ServerRespawn()` — 서버 전용. 새 seed를 뽑아 `_seed`에 쓰고 `_snapshotSentTo.Clear()`, `_felledGuard.Clear()`. 참가자는 `_seed.OnValueChanged`에서 `SpawnForest`.
- Produces: `IWoodChunkSpawner.ServerClearAll()` — 장부의 모든 조각을 Despawn.
- Produces: `ITeamMoney.Seeds`(`ReadOnlyReactiveProperty<int>`).
- Produces: `CoopPlayer.ReturnToSpawnRpc()` — `[Rpc(SendTo.Owner)]`, `OnNetworkPostSpawn`과 같은 순간이동.

- [ ] **Step 1: `NetworkForest.ServerRespawn`, `ServerClearAll`, `ITeamMoney.Seeds`, `ReturnToSpawnRpc` 추가.** 기존 테스트(가짜 `ITeamMoney`가 있으면 `Seeds` 추가) 컴파일 맞추기.
- [ ] **Step 2: `CoopRunSync` 구현** — 씬 `NetworkBehaviour, ICoopRun`. `[Inject] Construct(RerootSettings, NetworkForest, IForest, IWallet, Wallet, UpgradeService, IStatService, IWoodChunkSpawner, IGrindZone, IConnectionService)`.
  - NetworkVariable: `_state`, `_prestigeCount`, `_treesFelled`, `_lastSeedsGained`(서버 쓰기). 참가자는 값이 바뀌면 `CoopRunLedger.Restore`로 표시값(`RerootCost`, `SeedsPreview`)을 다시 계산.
  - 서버: `OnTreeFelledOnServer` → `ledger.CountFelled()` → `_treesFelled`.
  - `RequestReroot()` → `RerootServerRpc`. 서버: 보낸 사람 ≠ `NetworkManager.ServerClientId`면 무시. `ledger.TryReroot(wallet.Wood, out cost, out seeds)` 성공 시: `wallet.TrySpendWood(cost)`, `wallet.AddSeeds(seeds)`, `_lastSeedsGained = seeds`, 그다음 **판 초기화**: `upgrades.ResetRunUpgrades()`, `wallet.ClearWood()`, `spawner.ServerClearAll()`, 접속한 모든 `CoopPlayer.Backpack.ServerTakeAll()`, `grindZone.ServerClear()`, `networkForest.ServerRespawn()`.
  - `RequestStartRun()` → `StartRunServerRpc`. 호스트만. `ledger.TryStart()` 성공 시 `wallet.AddWood(round(Evaluate(StartingWood, 0)))`(Head Start), 모든 플레이어 `ReturnToSpawnRpc()`.
  - `IsHost` = `IConnectionService.IsHost`.
- [ ] **Step 3: `CoopLifetimeScope`에 `[SerializeField] CoopRunSync _coopRunSync`, `RerootSettings _rerootSettings` 추가, 빠지면 안내 예외. `RegisterComponent(_coopRunSync).As<ICoopRun>()`, `RegisterInstance(_rerootSettings)`.**
- [ ] **Step 4: 씬에 `CoopRunSync`(NetworkObject) 놓고 연결.** 씬 저장 후 범위 밖 참조 0.
- [ ] **Step 5: 확인** — EditMode 전체 통과, 콘솔 에러 0.

### Task 4: Tab 강화창 — 돈 강화만 + REROOT 칸

**Files:**
- Modify: `Assets/_Project/Scripts/Coop/CoopUpgradePresenter.cs`, `Assets/_Project/Scripts/UI/Views/ICoopUpgradeView.cs`, `Assets/_Project/Scripts/UI/CoopUpgradePanel.cs`, `Assets/_Project/Scripts/Editor/CoopUpgradePanelBuilder.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/CoopUpgradePresenterTests.cs`

**Interfaces:**
- Consumes: `ICoopRun`(Task 3).
- Produces: `ICoopUpgradeView`에 `void SetReroot(int _cost, int _seeds, bool _canAfford, bool _isHost)`, `Observable<Unit> OnRerootConfirmed`(창 안의 확인 창에서 Reroot를 눌렀을 때). 확인 창(Reroot / Cancel)은 뷰가 연다.
- Produces: 빌더가 쓰는 `CoopUpgradePanelBuilder.Filter(UpgradeCatalog, UpgradeCurrency) → List<UpgradeData>`(Task 5도 씀).

- [ ] **Step 1: 실패하는 테스트 추가** —
  - `Refresh_SkipsSeedUpgrades`: 카탈로그에 Wood 1개·Seed 1개 → 뷰의 `SetNode`가 Wood만 받는다.
  - `Refresh_SetsRerootFromRun`: 가짜 run(cost 500, seeds 3, IsHost true), 돈 600 → `SetReroot(500, 3, true, true)`.
  - `RerootConfirmed_CallsRequestReroot`.
  - `RerootCostChange_RefreshesWhenOpen`.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 프레젠터 구현** — 생성자에 `ICoopRun` 추가. `Refresh`는 `Currency == Wood`만. `run.RerootCost`·`SeedsPreview` 구독해 열려 있으면 갱신. REROOT 화면이 되면(`State == Rerooting`) Tab 창을 닫는다.
- [ ] **Step 4: 통과 확인.**
- [ ] **Step 5: 뷰** — `CoopUpgradePanel`에 REROOT 카드(오른쪽 위): 제목 "REROOT", 비용, "+{0} seeds", 버튼(**호스트 화면에만** 있다. 참가자 화면에는 버튼 자리에 "Only the host can reroot" 글자), 확인 창. 카드의 값·받을 씨앗은 모두에게 보인다. 한국어: "REROOT" 그대로, "+{0} seeds" → "씨앗 +{0}", "Only the host can reroot" → "REROOT는 호스트만 할 수 있어요", "Reroot the forest? Money and upgrades reset." → "숲을 되살릴까요? 돈과 강화가 처음으로 돌아가요.", "Cancel" → "취소".
- [ ] **Step 6: 빌더** — `PlaceNodes`가 `Filter(catalog, Wood)`만 놓고, REROOT 카드·확인 창을 만든다.
- [ ] **Step 7: 확인** — 테스트 통과, 콘솔 에러 0.

### Task 5: REROOT 화면(씨앗 강화창)

**Files:**
- Create: `Assets/_Project/Scripts/UI/UpgradeTreeView.cs`(노드·선·툴팁 공통 부분을 `CoopUpgradePanel`에서 옮김), `Assets/_Project/Scripts/UI/Views/IRerootView.cs`, `Assets/_Project/Scripts/UI/RerootPanel.cs`, `Assets/_Project/Scripts/Coop/RerootPresenter.cs`, `Assets/_Project/Scripts/Editor/RerootPanelBuilder.cs`(메뉴 `REROOT/Coop/Build Reroot Panel`)
- Modify: `Assets/_Project/Scripts/UI/CoopUpgradePanel.cs`(트리 부분을 `UpgradeTreeView`에 맡김), `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs`, `Assets/_Project/Scenes/CoopScene.unity`, `Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab`, 새 `Assets/_Project/Prefabs/UI/RerootPanel.prefab`
- Test: `Assets/_Project/Scripts/Editor/Tests/RerootPresenterTests.cs`, `Assets/_Project/Scripts/Editor/Tests/FakeRerootView.cs`, `Assets/_Project/Scripts/Editor/Tests/FakeCoopRun.cs`

**Interfaces:**
- Produces: `UpgradeTreeView` — `Observable<UpgradeData> OnNodeClicked`, `void SetNode(UpgradeData, UpgradeNodeState, int _level, int _nextCost)`, `void SetBalance(int)`(툴팁의 살 수 있음 표시), `void PlayPurchased(UpgradeData)`, `void PlayRejected(UpgradeData)`, `void SetLocalization(ILocalizationService)`.
- Produces: `IRerootView` — `void Show()`, `void Hide()`, `void SetSeedsGained(int)`, `void SetSeeds(int)`, `void SetPrestigeCount(int)`, `void SetHostControls(bool _isHost)`(호스트: Start 버튼 / 참가자: "Waiting for host..."), `Observable<Unit> OnStartClicked`, 그리고 `UpgradeTreeView`와 같은 노드 메서드(`OnNodeClicked`, `SetNode`, `PlayPurchased`, `PlayRejected`).

- [ ] **Step 1: 실패하는 테스트** — `RerootPresenterTests`:
  - `Rerooting_ShowsPanelAndOpensCursorWindow`: run.State → Rerooting ⇒ `Show` 1번, cursor `OpenWindow` 1번.
  - `Playing_HidesPanelAndRelocks`: Rerooting → Playing ⇒ `Hide`, `CloseWindow(true)`.
  - `Refresh_OnlySeedUpgrades_UsesSeedBalance`: Seed 강화 비용 2, Seeds 3 ⇒ 그 노드 `Affordable`, Wood 노드는 `SetNode`를 받지 않는다.
  - `NodeClicked_RequestsTeamPurchase`.
  - `StartClicked_CallsRequestStartRun`.
  - `HostControls_FollowRunIsHost`: IsHost false ⇒ `SetHostControls(false)`.
  - `ShowsSeedsGainedAndPrestige`: LastSeedsGained 7, PrestigeCount 2 ⇒ `SetSeedsGained(7)`, `SetPrestigeCount(2)`.
  - `JoinDuringRerooting_ShowsPanelOnStart`: Start 전에 State가 이미 Rerooting ⇒ `Start()` 뒤 `Show`.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: `RerootPresenter` 구현**(엔트리 포인트; `IRerootView, ICoopRun, IUpgradeService, UpgradeCatalog, ITeamMoney, ITeamUpgrades, ICoopCursor, ILocalPlayer`). 노드 상태는 `UpgradeNodeStateResolver.Resolve(upgrades, u, seeds, prestigeCount)`.
- [ ] **Step 4: 통과 확인.**
- [ ] **Step 5: `UpgradeTreeView`로 트리 코드 옮기기** — `CoopUpgradePanel` 동작은 그대로(기존 `CoopUpgradePresenterTests` 통과 유지).
- [ ] **Step 6: `RerootPanel` + 빌더** — 화면 가득 어두운 배경(DOTween 페이드), 제목 "REROOT", "+{0} seeds", "Seeds {0}", "Rerooted {0} times", 씨앗 트리(`Filter(catalog, Seed)`), Start 버튼 / 대기 글자. 한국어: "Seeds {0}" → "씨앗 {0}", "Rerooted {0} times" → "환생 {0}번", "Start" → "시작", "Waiting for host..." → "호스트를 기다리는 중...".
- [ ] **Step 7: 씬·스코프 연결** — `[SerializeField] RerootPanel _rerootPanel` → `As<IRerootView>()`, `RegisterEntryPoint<RerootPresenter>()`.
- [ ] **Step 8: 확인** — 테스트 통과, 콘솔 에러 0, `Unity_Camera_Capture`로 두 창 모양 확인.

### Task 6: 두 번 치기·행운 수확

**Files:**
- Create: `Assets/_Project/Scripts/Coop/ChanceRoll.cs`
- Modify: `Assets/_Project/Scripts/Coop/FirstPersonAttack.cs`, `Assets/_Project/Scripts/Coop/WoodChunkSpawner.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/ChanceRollTests.cs`

**Interfaces:**
- Produces: `static bool ChanceRoll.Hit(float _chance, float _roll)` — `_roll < clamp01(_chance)`(chance 0이면 항상 false, 1이면 항상 true). `static int ChanceRoll.DoubleIf(int _amount, float _chance, float _roll)`.

- [ ] **Step 1: 실패하는 테스트** — `Hit(0, 0)` false, `Hit(1, 0.999f)` true, `Hit(0.3f, 0.29f)` true, `Hit(0.3f, 0.3f)` false, `Hit(-1, 0)` false; `DoubleIf(5, 1, 0.5f)` 10, `DoubleIf(5, 0, 0)` 5.
- [ ] **Step 2: 실패 확인. Step 3: 구현. Step 4: 통과 확인.**
- [ ] **Step 5: 연결** — `FirstPersonAttack.HitServerRpc`: 대상마다 첫 타격 뒤 `target.CanTakeDamage && Hit(DoubleStrikeChance, Random.value)`면 한 번 더 `PlayerHit.Deal` + `BroadcastHit`. `WoodChunkSpawner.HandleTreeFelled`: `_wood = DoubleIf(_wood, Evaluate(DoubleWoodChance, 0), Random.value)`.
- [ ] **Step 6: 확인.**

### Task 7: 스킬 바탕 + 파편(Splinter)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/ISwingSkill.cs`, `Assets/_Project/Scripts/Coop/SwingContext.cs`, `Assets/_Project/Scripts/Coop/ServerHitDealer.cs`, `Assets/_Project/Scripts/Coop/SplinterSkill.cs`
- Restore: `Assets/_Project/Scripts/Player/Splinter.cs`(git `9666118^`에서 그대로), 테스트는 예전에 없었으므로 새로 쓴다
- Modify: `Assets/_Project/Scripts/Coop/FirstPersonAttack.cs`, `Assets/_Project/Scripts/Data/PlayerStatsData.cs`(예전 스킬 필드 복원: `_axeThrowRange` 6, `_axeThrowDuration` 0.7, `_axeThrowRadius` 0.6, `_axeThrowSpin` 1080, `_lightningRadius` 5, `_lightningMaxTargets` 5, `_lightningDamageMultiplier` 2, `_lightningChainRadius` 3, `_splinterRadius` 1.5 — 1인칭이라 반경은 `PlayerStatsData` 에셋에서 2배로 맞춤), `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/SplinterTests.cs`

**Interfaces:**
- Produces: `ServerHitDealer`(씬 싱글턴 등록, 서버 전용) — `DamageHit Deal(IDamageable _target, int _damage, float _critChance, float _critMultiplier, Vector3 _fallback)`: `PlayerHit.Deal` 후 나무면 `NetworkForest.BroadcastHit`. `FirstPersonAttack`의 지금 루프가 이걸 쓴다.
- Produces: `SwingContext`(readonly struct) — `ulong OwnerClientId`, `Vector3 Eye`, `Vector3 Forward`, `Vector3 AttackPoint`, `int Damage`, `float CritChance`, `float CritMultiplier`, `IReadOnlyList<Vector3> FelledPositions`(이번 휘두르기로 쓰러진 나무 자리).
- Produces: `ISwingSkill.ServerOnSwing(in SwingContext _context)`. `FirstPersonAttack`은 `IReadOnlyList<ISwingSkill>`을 주입받아 판정 뒤 차례로 부른다.

- [ ] **Step 1: 실패하는 테스트** — `Splinter.Damage(10, 0.25f)` 3(반올림), `Damage(1, 0.1f)` 1(최소 1), `Damage(10, 0)` 0, `Damage(10, -1)` 0.
- [ ] **Step 2~4: 실패 확인 → `Splinter.cs` 복원 → 통과.**
- [ ] **Step 5: `ServerHitDealer`·`SwingContext`·`ISwingSkill` 만들고 `FirstPersonAttack`을 옮긴다**(동작 변화 없음, 쓰러짐은 Deal 전 `CanTakeDamage` true → 뒤 false로 판단).
- [ ] **Step 6: `SplinterSkill`** — 비율 `Evaluate(SplinterDamage, 0)` > 0일 때 `FelledPositions`마다 `DamageableQuery.Collect(자리, SplinterRadius)` 대상에 `Splinter.Damage` 만큼 `ServerHitDealer.Deal`(치명타 없음). 파편으로 쓰러진 나무는 다시 터지지 않는다(이 스킬 안에서만 돌고 `FelledPositions`에 넣지 않음).
- [ ] **Step 7: 스코프** — `Register<ServerHitDealer>(Singleton)`, `Register<SplinterSkill>(Singleton).As<ISwingSkill>()`.
- [ ] **Step 8: 확인.**

### Task 8: 번개(Lightning)

**Files:**
- Restore: `Assets/_Project/Scripts/Player/LightningTargets.cs`, `Assets/_Project/Scripts/Editor/Tests/LightningTargetsTests.cs`(git `9666118^`)
- Create: `Assets/_Project/Scripts/Coop/LightningSkill.cs`(서버 판정), `Assets/_Project/Scripts/Coop/SkillEffects.cs`(씬 NetworkBehaviour, 모든 화면 연출 RPC), `Assets/_Project/Scripts/Coop/LightningBoltView.cs`(풀에서 꺼내 쓰는 LineRenderer + 빛)
- Modify: `CoopLifetimeScope.cs`, `CoopScene.unity`

**Interfaces:**
- Produces: `SkillEffects.PlayLightning(Vector3[] _strikes, Vector3[] _chainFrom, Vector3[] _chainTo)`(서버가 부르면 `[Rpc(SendTo.Everyone)]`로 모두 그린다), `SkillEffects.PlayAxeThrow(ulong _ownerClientId, Vector3 _start, Vector3 _far, float _duration)`(Task 9).

- [ ] **Step 1: 테스트 복원 후 실행** — 예전 `LightningTargetsTests` 통과.
- [ ] **Step 2: `LightningSkill`** — `Hit(Evaluate(LightningChance, 0), Random.value)`일 때: 플레이어 둘레 `LightningRadius` 안 나무 자리를 모아 `LightningTargets.Pick`(최대 `LightningMaxTargets`) → 피해 `round(Damage × LightningDamageMultiplier)`(대상마다 치명타 따로) → `chains = floor(Evaluate(LightningChains, 0))`번 `PickChain`(`LightningChainRadius`) → `SkillEffects.PlayLightning`. 후보 목록은 재사용 리스트(할당 없음).
- [ ] **Step 3: 연출** — 예전 `LightningSkill`의 선·빛 값(색 `(0.8,0.92,1)`, 높이 9, 폭 0.18, 마디 9, 흔들림 0.45, 0.28초, 빛 8/7) 그대로, 풀 사용.
- [ ] **Step 4: 스코프·씬** — `Register<LightningSkill>.As<ISwingSkill>()`, `SkillEffects` 씬 오브젝트 등록.
- [ ] **Step 5: 확인.**

### Task 9: 도끼 던지기(Axe Throw)

**Files:**
- Restore: `Assets/_Project/Scripts/Player/ThrownAxePath.cs`, `Assets/_Project/Scripts/Editor/Tests/ThrownAxePathTests.cs`(git `9666118^`)
- Create: `Assets/_Project/Scripts/Coop/AxeThrowSkill.cs`(서버: 경로 따라 판정), `Assets/_Project/Scripts/Coop/ThrownAxeView.cs`(모든 화면: 풀 도끼 모델이 같은 경로로 날아감)
- Modify: `SkillEffects.cs`, `CoopLifetimeScope.cs`

- [ ] **Step 1: 테스트 복원 후 실행** — 통과.
- [ ] **Step 2: `AxeThrowSkill`** — `Hit(Evaluate(AxeThrowChance, 0), Random.value)`일 때 시작 = 눈 앞, 끝 = 시작 + 정면(수평) × `AxeThrowRange`. UniTask(`CancellationToken`은 스킬 Dispose 토큰)로 `AxeThrowDuration` 동안 프레임마다 `ThrownAxePath.Position(start, far, 주인 위치, t)`에서 `DamageableQuery.Collect(…, AxeThrowRadius)` → 가는 길·오는 길 각각 대상당 한 번 `ServerHitDealer.Deal`(공격력·치명타는 SwingContext). 한 플레이어가 동시에 날릴 수 있는 도끼는 하나.
- [ ] **Step 3: 연출** — `SkillEffects.PlayAxeThrow` → 모든 화면에서 `ThrownAxeView`(풀)가 DOTween 선형으로 같은 경로·회전(`AxeThrowSpin`)을 그린다. 도끼 모델은 플레이어 도끼 프리팹의 메시를 쓴다.
- [ ] **Step 4: 스코프** — `Register<AxeThrowSkill>.As<ISwingSkill>()`.
- [ ] **Step 5: 확인.**

### Task 10: 운반 드론(Hauler Drone)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/HaulerTargeting.cs`, `Assets/_Project/Scripts/Coop/HaulerDrone.cs`(NetworkBehaviour), `Assets/_Project/Scripts/Coop/HaulerFleet.cs`(서버: 드론 수 맞추기), `Assets/_Project/Prefabs/Coop/HaulerDrone.prefab`
- Modify: `CoopSettings.cs`(`_haulerSpeed` 3, `_haulerTakeRatio` 0.3, `_haulerFlyHeight` 12, `_haulerReachDistance` 2), `CoopLifetimeScope.cs`(`_injectedPrefabs`·`NetworkManager` 프리팹 목록에 드론 추가), `CoopScene.unity`
- Test: `Assets/_Project/Scripts/Editor/Tests/HaulerTargetingTests.cs`

**Interfaces:**
- Produces: `static int HaulerTargeting.Pick(IReadOnlyList<int> _backpackCounts, IReadOnlyList<bool> _claimed)` — 아직 다른 드론이 가지 않은(`_claimed` false) 사람 중 가방이 가장 많은 사람 번호, 없으면(모두 0이거나 비었으면) -1. 같으면 앞 번호.
- Produces: `static int HaulerTargeting.TakeAmount(int _count, float _ratio)` — `ratio`를 0~1로 자르고 `ceil(count × ratio)`, count ≤ 0 또는 ratio ≤ 0이면 0, ratio ≥ 1이면 count 전부.

- [ ] **Step 1: 실패하는 테스트** —
  - `Pick_MostFull`: [3, 9, 5] → 1.
  - `Pick_SkipsClaimed`: [3, 9, 5], claimed [F, T, F] → 2.
  - `Pick_AllEmpty_ReturnsMinusOne`: [0, 0] → -1; 빈 목록 → -1.
  - `Pick_Tie_First`: [4, 4] → 0.
  - `TakeAmount_Ratio`: (10, 0.3) 3, (7, 0.3) 3, (10, 1) 10, (10, 1.5) 10, (0, 0.5) 0, (10, 0) 0, (1, 0.3) 1.
- [ ] **Step 2~4: 실패 확인 → 구현 → 통과.**
- [ ] **Step 5: `HaulerDrone`** — 서버가 움직임(`NetworkTransform` 서버 권한), 상태: `Home`(분쇄기 `DropPoint` 위 대기) → `ToPlayer` → `ToHome` → 내려놓기. 이동은 서버에서만 R3 `Observable.EveryUpdate().Subscribe(...).AddTo`(스폰 때 구독, 디스폰 때 해제), 높이 `HaulerFlyHeight`로 곧게(대상 가까이에서만 내려감). 대상에게 `HaulerReachDistance` 안이면 `Backpack.ServerTake(TakeAmount(count, Evaluate(HaulerTakeRatio, HaulerTakeRatio)))`. 집에 오면 `IGrindZone.ServerAdd(실은 양)`, 다 못 넣으면 남은 양을 들고 기다렸다가 다시 넣는다. 대상이 사라지거나 가방이 비면 다시 고르고, 없으면 집으로. 속도 `Evaluate(HaulerSpeed, HaulerSpeed)`.
- [ ] **Step 6: `HaulerFleet`**(엔트리 포인트, 서버만) — `IStatService.OnChanged`마다 `floor(Evaluate(HaulerCount, 0))`만큼 드론을 풀에서 스폰/디스폰. 환생으로 강화가 초기화되면 0대가 된다. 누가 어느 플레이어를 맡았는지(`_claimed`)를 들고 있다.
- [ ] **Step 7: 드론 모델** — 이번엔 작은 나무 상자 + 프로펠러 모양의 기본 도형 조합(ProBuilder 없이 프리미티브, 텍스처 가이드의 색 범위). VARCO 모델은 나중.
- [ ] **Step 8: 확인** — 테스트 통과, 콘솔 에러 0.

### Task 11: 목재 순간이동(Wood Warp, Q)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/Cooldown.cs`, `Assets/_Project/Scripts/Coop/PlayerWarp.cs`(플레이어 프리팹의 NetworkBehaviour)
- Modify: `Assets/_Project/Input/PlayerInputAction.inputactions`·`PlayerInputAction.cs`(Player 맵에 `Warp` 버튼, `<Keyboard>/q`; C# 다시 생성), `Assets/_Project/Scripts/Coop/CoopPlayer.cs`(Bind/Unbind), `Assets/_Project/Prefabs/Coop/CoopPlayer.prefab`, `CoopSettings.cs`(`_warpCooldownSeconds` 60), `ICoopHudView.cs`·`CoopHud.cs`·`CoopHudPresenter.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/CooldownTests.cs`

**Interfaces:**
- Produces: `Cooldown` — `bool IsReady(double _now)`, `double Remaining(double _now)`(0 이상), `void Start(double _now, float _seconds)`.
- Produces: `PlayerWarp.ReadyAtView`(`ReadOnlyReactiveProperty<double>`, 서버 시간 기준) — HUD가 남은 초를 그린다. `bool IsUnlocked` = `Evaluate(WarpUnlock, 0) >= 1`(호스트가 `NetworkVariable<bool>`로 나눔).
- Produces: `ICoopHudView.SetWarp(bool _isVisible, int _secondsLeft)`.

- [ ] **Step 1: 실패하는 테스트** — 새 Cooldown은 바로 ready; `Start(10, 60)` 뒤 `IsReady(69.9)` false, `Remaining(40)` 30, `IsReady(70)` true; 음수 시간 `Start(0, -5)` → 바로 ready.
- [ ] **Step 2~4: 실패 확인 → 구현 → 통과.**
- [ ] **Step 5: `PlayerWarp`** — Q `performed`(커서 잠김일 때만) → `WarpServerRpc`. 서버: 보낸 사람 = 주인, 열림, ready, 가방 > 0일 때 `amount = min(가방, grindZone 빈 공간)` → `Backpack.ServerTake(amount)` → `IGrindZone.ServerAdd(amount)` → `Cooldown.Start(serverTime, Evaluate(WarpCooldown, WarpCooldownSeconds))`. 넣은 양이 0이면 대기 시간을 쓰지 않는다. 짧은 연출: 플레이어 자리와 분쇄기에 파티클(모든 화면 RPC).
- [ ] **Step 6: HUD** — 열렸을 때만 오른쪽 아래 "Q Warp" / "Q {0}s". 한국어 "Q 순간이동", "Q {0}초".
- [ ] **Step 7: 확인.**

### Task 12: 강화 데이터·창 만들기·번역

**Files:**
- Create: `Assets/_Project/Data/Upgrades/Coop/` 아래 새 `UpgradeData` 에셋들, `Assets/_Project/Data/Upgrades/Coop/Seed/` 아래 씨앗 강화 에셋들
- Modify: `UpgradeCatalog_02_Coop.asset`, 기존 `CoopUpgrade_01~03_HonedEdge*`(폭 줄이기), `LocalizationTable_01_Default.asset`, 두 창 프리팹(빌더로 다시 만들기), `PlayerStatsData` 에셋(스킬 반경)

에셋은 RunCommand 에디터 코드로 만든다. `_id`는 파일 이름과 같게(예: `CoopUpgrade_15_HonedEdge4`). 다음 칸은 앞 칸을 선행으로. 아래 숫자는 처음 값이고 플레이하며 맞춘다.

**돈 강화(Wood)** — 줄 / 칸 / 수치 / 칸당 값(Flat, Percent는 %) / 최대 레벨 / 첫 칸 비용(다음 칸 ×8):

| 줄 | 칸 | 수치 | 칸당 값 | 레벨 | 첫 비용 |
|---|---|---|---|---|---|
| Honed Edge I~IV | 4 | `AttackDamage` | +1 | 3 | 40 |
| Swift Swing I~III | 3 | `AttacksPerSecond` | +8% | 3 | 60 |
| Wide Swing I~III | 3 | `AttackRadius` | +15% | 3 | 80 |
| Long Reach I~II | 2 | `AttackReach` | +0.25 | 2 | 100 |
| Keen Edge I~II | 2 | `CritChance` | +0.05 | 3 | 120 |
| Brutal Edge (Keen Edge II 다음) | 1 | `CritMultiplier` | +0.5 | 2 | 2000 |
| Double Strike I~II | 2 | `DoubleStrikeChance` | +0.08 | 3 | 300 |
| Splinter I~II | 2 | `SplinterDamage` | +0.15 | 2 | 500 |
| Boomerang (선행: 씨앗 Axe Throw I) | 1 | `AxeThrowChance` | +0.05 | 3 | 1500 |
| Storm Caller (선행: 씨앗 Lightning I) | 1 | `LightningChance` | +0.04 | 3 | 1500 |
| Roomy Pack I~III | 3 | `BackpackCapacity` | 기존 값 유지 | 기존 | 기존 |
| Grinder Overdrive I~III | 3 | `GrindSpeed` | 기존 유지 | 기존 | 기존 |
| Quick Feed I~III | 3 | `FeedSpeed` | +1 | 5 | 30 |
| Big Hopper I~III | 3 | `HopperCapacity` | +50 | 5 | 40 |
| Prime Timber I~III | 3 | `MoneyPerWood` | 기존 유지 | 기존 | 기존 |
| Bountiful Harvest I~II | 2 | `WoodGain` | +20% | 3 | 150 |
| Lucky Harvest I~II | 2 | `DoubleWoodChance` | +0.06 | 3 | 200 |
| Trail Boots I~III | 3 | `MoveSpeed` | 기존 유지(III 새로 +0.5) | 기존 | 기존 |
| Hauler Drone I | 1 | `HaulerCount` +1 | | 1 | 800 |
| Hauler Drone II | 1 | `HaulerSpeed` +2, `HaulerTakeRatio` +0.2 | | 1 | 3000 |
| Hauler Drone III | 1 | `HaulerCount` +1 | | 1 | 10000 |
| Hauler Drone IV | 1 | `HaulerSpeed` +2, `HaulerTakeRatio` +0.25 | | 1 | 30000 |
| Hauler Drone V | 1 | `HaulerTakeRatio` +0.25(합 1.0) | | 1 | 80000 |
| Warp Charge I~II (선행: 씨앗 Wood Warp) | 2 | `WarpCooldown` | -20% | 2 | 1000 |

**씨앗 강화(Seed)** — 모두 2칸(I → II), 칸당 레벨 1, 비용 I 1·II 3:

| 줄 | 수치 | 칸당 값 |
|---|---|---|
| Axe Throw | `AxeThrowChance` | +0.1 |
| Lightning | I `LightningChance` +0.1 / II `LightningChains` +1 |
| Heartwood | `AttackDamage` | +1 |
| Swift Roots | `AttacksPerSecond` | +10% |
| Wide Roots | `AttackRadius` | +15% |
| Rich Soil | `MoneyPerWood` | +1 |
| Head Start | `StartingWood` | +200 |
| Fleet Roots | `MoveSpeed` | +0.5 |
| Deep Pockets | `BackpackCapacity` | +20 |
| Roaring Grinder | `GrindSpeed` | +25% |
| Wood Warp (1칸, 비용 2) | `WarpUnlock` | +1 |

- [ ] **Step 1: 에셋 만들기**(RunCommand) → 카탈로그에 넣기(돈 줄 → 씨앗 줄 순).
- [ ] **Step 2: 설명·이름 번역** — 강화마다 영어 이름·설명과 한국어 항목(`\uXXXX`). 예: "Hauler Drone I" → "운반 드론 I", "Takes wood from backpacks and feeds the grinder" → "가방의 목재를 가져가 분쇄기에 넣어요".
- [ ] **Step 3: `REROOT/Coop/Build Upgrade Panel`, `REROOT/Coop/Build Reroot Panel` 실행, CoopScene 저장.**
- [ ] **Step 4: `REROOT/Validate Upgrade Tree` 통과**(돈·씨앗을 건너는 선행은 허용되는지 확인; 막히면 검사기에 "다른 재화 선행 허용"을 넣고 테스트 추가).
- [ ] **Step 5: 확인** — EditMode 전체 통과, 콘솔 에러 0, 두 창 캡처.

### Task 13: 문서·마무리

**Files:**
- Modify: `Docs/ARCHITECTURE.md`(CoopRunSync/ICoopRun, RerootPresenter/IRerootView, UpgradeTreeView, ServerHitDealer·ISwingSkill·스킬 3종·SkillEffects, GrinderHopper·GrinderPileView, HaulerDrone/HaulerFleet, PlayerWarp, RerootSettings, 새 StatType), `CLAUDE.md`(표의 Team upgrades·Wood/grinder 줄에 REROOT·씨앗 창·드론·순간이동 한 줄씩), `Docs/GAME_DESIGN.md`(환생·강화·운반), `Docs/specs/2026-12-03-coop-first-person-redesign-design.md`(4.5절에 새 설계 문서 링크)

- [ ] **Step 1: 문서 고치기**(한국어, 표, 실제 이름만).
- [ ] **Step 2: 최종 확인** — EditMode 전체 통과, 콘솔 에러 0.
- [ ] **Step 3: 사용자에게 플레이 시험 요청**(혼자 호스트: 강화 사기 → REROOT → 씨앗 강화 → 시작, 드론·Q, 분쇄기 숫자·더미; 가능하면 Multiplayer Play Mode 2명). 플레이 모드 들어가기 전에 알린다.
- [ ] **Step 4: 커밋은 사용자가 요청할 때** — 코드 `feat:`(작업 단위로 나눠), 문서 `doc:` 따로.
