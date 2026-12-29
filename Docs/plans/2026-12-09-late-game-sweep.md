# 후반 숲 쓸기·REROOT 마감·엔딩 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 환생 스킬을 다 사면 REROOT가 막히고, 후반엔 한 번에 수십 그루를 넘기며, 100만 그루를 다 베면 엔딩이 뜨게 하고, 4명 기준 엔딩까지 2~3시간이 되게 수치를 맞춘다.

**Architecture:** 판 흐름 규칙은 `CoopRunLedger`(순수)에 넣고 `CoopRunSync`가 네트워크로 나눈다. 숲 쓸기는 기존 `SplinterSkill`·`LightningSkill`·`AttackRadius`를 넓힌다. 타격 방송은 `NetworkForest`에서 네트워크 틱마다 묶어 보낸다. 수치는 실제 에셋을 읽는 밸런스 시뮬레이션으로 맞춘다.

**Tech Stack:** Unity 6000.3, NGO, VContainer, R3, UniTask, EditMode 테스트(NUnit).

**Spec:** `Docs/specs/2026-12-09-late-game-sweep-design.md`

## Global Constraints

- CLAUDE.md 1번 규칙: 새 저장·스포너·연결 시스템 금지. `CoopWorldStore`·`Forest`·`ServerHitDealer`·`ISwingSkill`을 넓힌다.
- `Update` 금지. 서버 반복 작업은 `NetworkManager.NetworkTickSystem.Tick`(스폰 때 구독, 디스폰 때 해제).
- 새 `StatType`은 끝에 붙인다: `SplinterChain`(31), `SplinterRadius`(32), `LightningTargets`(33).
- 수치는 SO에. 화면 문구는 영어 + `LocalizationTable_01_Default` 한국어.
- 테스트: `Unity_RunCommand`로 `TestRunnerApi` EditMode 전체 실행, 결과 파일 `pass N fail 0`.
- 커밋은 `feat:`/`fix:`/`doc:` + 한국어. 사용자가 요청할 때만 푸시·PR.

## Review Focus

- 엔딩 직후 다시 호스트: 엔딩 창이 다시 뜨지 않고 REROOT도 막혀 있어야 한다 → Task 2 `Restore_Ended_StaysEnded`.
- 엔딩 순간 REROOT 화면 중(Rerooting)이면: 엔딩은 Playing에서만 일어난다 → Task 2 `TryEnd_WhileRerooting_ReturnsFalse`.
- 연쇄가 같은 나무를 두 번 세거나 끝없이 돌기: 쓰러진 나무만 다음 파도로, 상한에서 멈춘다 → Task 4 `Run_StopsAtMaxHits`, `Run_DoesNotRevisitFelled`.
- 묶음 방송이 한 RPC에 너무 커짐: 덩어리로 나눈다 → Task 3 `Drain_SplitsIntoChunks`.
- REROOT로 숲이 바뀌는 순간 남은 옛 숲 타격: `ServerRespawn`에서 묶음을 비운다 → Task 3 `Clear_DropsPending`.

---

### Task 1: REROOT 마감

**Files:**
- Modify: `Scripts/Coop/CoopRunLedger.cs`, `Scripts/Coop/ICoopRun.cs`, `Scripts/Coop/CoopRunSync.cs`, `Scripts/Coop/CoopUpgradePresenter.cs`, `Scripts/UI/Views/ICoopUpgradeView.cs`(+ 구현 뷰), `Scripts/Editor/CoopUpgradePanelBuilder.cs`
- Create: `Scripts/Upgrade/SeedUpgradeProgress.cs`
- Test: `Scripts/Editor/Tests/CoopRunLedgerTests.cs`, `Scripts/Editor/Tests/SeedUpgradeProgressTests.cs`

**Interfaces:**
- Produces: `CoopRunLedger.TryReroot(int _money, bool _isFinalForest, out int _cost, out int _seeds)`; `SeedUpgradeProgress.AllOwned(IEnumerable<UpgradeData> _upgrades, Func<UpgradeData, int> _levelOf) : bool`(씨앗 강화만, 비어 있으면 false); `ICoopRun.IsFinalForest : ReadOnlyReactiveProperty<bool>`; `ICoopUpgradeView.SetReroot(int _cost, int _seeds, bool _canAfford, bool _isHost, bool _isFinalForest)`.

- [ ] 실패 테스트: `TryReroot_FinalForest_ReturnsFalse`(돈 충분 + final → false, 횟수 그대로), `AllOwned_AllSeedMax_True`, `AllOwned_OneMissing_False`, `AllOwned_IgnoresWoodUpgrades`, `AllOwned_NoSeedUpgrades_False`.
- [ ] 실행 → 컴파일 실패/FAIL 확인.
- [ ] 구현. `CoopRunSync`는 서버·참가자 모두 `IUpgradeService.OnLevelChanged`마다 `SeedUpgradeProgress.AllOwned`로 `IsFinalForest`를 다시 계산하고(카탈로그 `UpgradeCatalog` 주입), REROOT RPC에서 그 값을 넘긴다.
- [ ] Tab 창 REROOT 자리: final이면 버튼을 숨기고 `"Final forest: fell all 1,000,000 trees"`(한국어 "마지막 숲: 100만 그루를 모두 베세요") 글자를 보인다. `CoopUpgradePanelBuilder`에 글자를 추가하고 `REROOT/Coop/Build Upgrade Panel`을 RunCommand로 실행.
- [ ] 테스트 전체 통과 → 커밋 `feat: 환생 스킬을 다 사면 REROOT 막기`.

### Task 2: 엔딩·플레이 시간

**Files:**
- Modify: `Scripts/Coop/CoopRunState.cs`(`Ended` 추가), `CoopRunLedger.cs`, `ICoopRun.cs`, `CoopRunSync.cs`, `Scripts/Core/Save/CoopWorldData.cs`, `Scripts/Coop/CoopWorldSaver.cs`, `Scripts/Coop/CoopLifetimeScope.cs`
- Create: `Scripts/Coop/PlayClock.cs`, `Scripts/UI/Views/IEndingView.cs`, `Scripts/UI/EndingPanelView.cs`, `Scripts/Coop/EndingPresenter.cs`, `Scripts/Editor/EndingPanelBuilder.cs`
- Test: `CoopRunLedgerTests.cs`, `PlayClockTests.cs`, `CoopWorldDataTests.cs`

**Interfaces:**
- Produces: `CoopRunLedger.TryEnd(int _felled, int _goal) : bool`(Playing이고 felled ≥ goal이면 Ended); `Ended`에서는 `TryReroot`·`CountFelled` 무시; `PlayClock(double _savedSeconds, double _startTime)`, `Total(double _now) : double`; `CoopWorldData.PlaySeconds : double`, `HasSeenEnding : bool`(From·Clone 복사); `ICoopRun.EndingPlaySeconds : ReadOnlyReactiveProperty<double>`; `IEndingView { Show(double _playSeconds, int _rerootCount); Hide(); Observable<Unit> OnTitleClicked }`.

- [ ] 실패 테스트: `TryEnd_GoalReached_Ends`, `TryEnd_BelowGoal_False`, `TryEnd_WhileRerooting_ReturnsFalse`, `Ended_TryReroot_False`, `Restore_Ended_StaysEnded`, `PlayClock_AddsElapsedToSaved`, `PlayClock_NegativeElapsed_Clamped`, `From_CopiesPlaySecondsAndEnding`, `Clone_CopiesPlaySecondsAndEnding`.
- [ ] 실행 → FAIL 확인.
- [ ] 구현. 서버: `OnTreeFelledOnServer`에서 `TryEnd(forest.FelledCount, CoopSettings.TreeGoal)`가 참이면 `EndingPlaySeconds`를 넣고 바로 저장. 플레이 시간은 호스트 세션 동안 전부 센다(REROOT 화면 포함, 제 판단). 불러올 때 `HasSeenEnding`이면 Ended로 복원.
- [ ] `EndingPresenter`: `State`가 이번 세션에 Playing → Ended로 바뀔 때만 창을 연다(`ICoopCursor.OpenFixedWindow`). 버튼 Title은 `LeavePresenter`와 같은 흐름(호스트면 저장 후 `IConnectionService.Shutdown`). 문구: "The forest is gone. You felled all 1,000,000 trees!", "Play time {0}", "REROOTs {0}", "Title".
- [ ] `EndingPanelBuilder`(메뉴 `REROOT/Coop/Build Ending Panel`)로 패널을 만들고 `CoopScene`의 `CoopLifetimeScope`에 연결.
- [ ] 테스트 전체 통과 → 커밋 `feat: 100만 그루를 다 베면 엔딩, 플레이 시간 저장`.

### Task 3: 숲 타격 묶어 보내기

**Files:**
- Create: `Scripts/Tree/ForestHitBatch.cs`
- Modify: `Scripts/Coop/NetworkForest.cs`
- Test: `Scripts/Editor/Tests/ForestHitBatchTests.cs`

**Interfaces:**
- Produces: `ForestHitBatch(int _maxPerChunk)`, `Add(int _index, int _damage, bool _isCritical)`, `bool HasPending`, `bool TryDrainChunk(List<int> _indices, List<int> _damages, List<bool> _crits)`(최대 `_maxPerChunk`개, 넣은 순서 유지), `Clear()`.

- [ ] 실패 테스트: `Drain_KeepsOrder`, `Drain_SplitsIntoChunks`(2500개, 덩어리 1000 → 1000·1000·500), `Clear_DropsPending`, `Drain_Empty_False`.
- [ ] 실행 → FAIL.
- [ ] 구현. `BroadcastHit`는 묶음에 넣기만 한다. 서버 틱마다 덩어리별로 `TreeHitsClientRpc(int[] _indices, int[] _damages, bool[] _crits)`(조립 중이면 하나씩 `QueueHit`). `ServerRespawn` 직전 `Clear()`. 덩어리 크기는 `CoopSettings`(`_hitBatchSize` = 1000).
- [ ] 테스트 전체 통과 → 커밋 `feat: 나무 타격을 네트워크 틱마다 묶어 보내기`.

### Task 4: 쓸기 효과

**Files:**
- Modify: `Scripts/Core/Stats/StatType.cs`, `Scripts/Coop/SplinterSkill.cs`, `Scripts/Coop/LightningSkill.cs`, `Scripts/Data/PlayerStatsData.cs`(`_splinterMaxHits` = 400)
- Create: `Scripts/Player/SplinterChain.cs`
- Test: `Scripts/Editor/Tests/SplinterChainTests.cs`

**Interfaces:**
- Produces: `SplinterChain.Run(IReadOnlyList<Vector3> _start, int _extraWaves, int _maxHits, Action<Vector3, List<int>> _query, Func<int, SplinterHit> _hit) : int`(친 횟수). `SplinterHit`은 `readonly struct (bool IsFelled, Vector3 Position)`. 파도 0 = 시작 자리, 파도마다 그 파도에서 쓰러진 자리가 다음 시작, `_extraWaves`번까지.

- [ ] 실패 테스트: `Run_NoExtraWaves_HitsOnlyAroundStart`, `Run_OneExtraWave_SpreadsFromFelled`, `Run_StopsAtMaxHits`, `Run_DoesNotRevisitFelled`(같은 번호를 쓰러진 뒤 다시 치지 않음), `Run_EmptyStart_Zero`.
- [ ] 실행 → FAIL.
- [ ] 구현. `SplinterSkill`: 반지름 = `Evaluate(SplinterRadius, _data.SplinterRadius)`, 파도 = `FloorToInt(Evaluate(SplinterChain, 0))`, 상한 = `_data.SplinterMaxHits`. 맞히기는 `_dealer.DealTree`. `LightningSkill`: 대상 수 = `FloorToInt(Evaluate(LightningTargets, _data.LightningMaxTargets))`.
- [ ] 테스트 전체 통과 → 커밋 `feat: 파편 연쇄·번개 대상 수 강화 효과`.

### Task 5: 시뮬레이션으로 수치 맞추기·새 강화

**Files:**
- Modify: `Data/Coop/RerootSettings_01_Default.asset`, `Data/Coop/CoopSettings_01_Default.asset`, 기존 강화 에셋(필요한 것만), `Data/Localization/LocalizationTable_01_Default`
- Create: `Data/Upgrades/Coop/CoopUpgrade_5x_*.asset`(충격파 `AttackRadius`, 연쇄 `SplinterChain`, 파편 반지름 `SplinterRadius`, 회수 후반), `Data/Upgrades/Coop/Seed/SeedUpgrade_2x_*.asset`(번개 대상 `LightningTargets`, 연쇄 등), `UpgradeCatalog_02_Coop`에 추가
- 시뮬레이터: `ArtSource/Scripts/balance/balance_sim.py`(깃 밖, Blender 파이썬으로 실행)

- [ ] 시뮬레이터에 넣기: 휘두르기 한 번에 맞는 나무 수 = 숲 가장자리 반원 안 밀도 × π·반지름², 연쇄 파도, 번개 대상 수, 새 스탯.
- [ ] 목표에 맞을 때까지 수치 조정: 4명 엔딩까지 2~3시간, REROOT 4~6번, 혼자 12시간 이하, 사는 사이 가장 긴 기다림 5분 이하.
- [ ] 강화창 다시 만들기(`Build Upgrade Panel`, `Build Reroot Panel`), `Validate Upgrade Tree` 오류 0.
- [ ] 테스트 전체 통과, 콘솔 오류 0 → 커밋 `feat: 후반 쓸기 강화 추가, 4명 2~3시간 엔딩에 맞춘 밸런스`.

### Task 6: 문서

- [ ] `ARCHITECTURE.md`(REROOT 마감, 엔딩·`EndingPresenter`, `ForestHitBatch`, `SplinterChain`, 새 스탯), `GAME_DESIGN.md`(루프·REROOT·엔딩·밸런스 목표), `CLAUDE.md` REROOT 행. 설계·계획 문서와 함께 커밋 `doc: 후반 쓸기·REROOT 마감·엔딩 문서 반영`.
- [ ] 사용자에게 플레이 테스트 요청(엔딩은 치트 없이 확인이 어려우므로 `TreeGoal`을 낮춘 테스트 설정을 제안).
