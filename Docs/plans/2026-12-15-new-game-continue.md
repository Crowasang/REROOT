# 처음부터 / 이어하기 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 타이틀에서 호스트를 열 때 이어하기(세이브 있을 때만)와 처음부터(확인 뒤 게임 칸만 비움)를 고른다.

**Architecture:** 세이브 파일은 그대로 하나(`save.json`). 그 안의 게임 칸(`SaveData.CoopWorld`)만 비우는 `ICoopWorldStore.ResetWorld()`와 이어할 게 있는지 보는 `HasProgress`를 기존 세이브 쪽에 더한다. 접속 창(`ConnectPresenter`/`IConnectView`)이 버튼과 확인 창을 다룬다.

**Tech Stack:** Unity 6000.3, VContainer, R3, UniTask, NUnit EditMode.

## 설계 (사용자 승인 2026-12-15)

- 세이브가 있으면 접속 창에 **Continue**(지금의 Host와 같음)와 **New Game**. 없으면 **Host** 하나(처음 하는 사람에게 처음부터·이어하기는 헷갈림).
- New Game → 확인 창 "Start a new game?" / "Team money, upgrades, seeds and the forest will be erased." [Start] [Cancel]. Start = 게임 칸 비우기 → 저장 → 호스트 열기. Cancel = 확인 창 닫기.
- 언어·볼륨은 남는다(`ISaveService.ResetAll()`은 파일째 지워 쓰지 않음).
- Join 쪽은 그대로(호스트 세이브로 논다).
- "이어할 게 있다" = 돈·씨앗·강화(레벨 > 0)·환생·벤 나무·REROOT 중·엔딩 봄·다 벰·숲 기록·플레이 시간 중 하나라도 있음.
- 진 것: 세이브 슬롯 여러 개(요청 없음), 엔딩 창의 처음부터 버튼(사용자가 타이틀만 고름).

## Global Constraints

- 화면 글은 영어 + `LocalizationTable_01_Default` 한국어: New Game → 처음부터, Start a new game? → 처음부터 시작할까요?, Team money, upgrades, seeds and the forest will be erased. → 팀 돈, 강화, 씨앗, 숲이 모두 지워져요. (Continue·Host·Start·Cancel은 이미 있음)
- Update 금지, 생성자 주입, 테스트 먼저, 문서는 따로 `doc:` 커밋.

## Review Focus

- 처음부터 → Cancel → Continue: 세이브가 그대로여야 한다 (Task 2 `NewGameCancel_KeepsSave`).
- 처음부터를 두 번 눌러도 호스트는 한 번만 연다 (Task 2 `NewGameStart_Twice_HostsOnce`).
- 접속 실패로 창에 돌아왔을 때 버튼이 다시 눌린다(지금과 같음).

---

### Task 1: 게임 칸 비우기와 이어할 게 있는지

**Files:** Modify `Scripts/Core/Save/CoopWorldData.cs`, `Scripts/Core/Interfaces/ICoopWorldStore.cs`, `Scripts/Core/Save/CoopWorldStore.cs`; Test `Editor/Tests/CoopWorldDataTests.cs`, `CoopWorldStoreTests.cs` (+ 가짜 `ICoopWorldStore`가 있는 테스트 파일)

**Interfaces:** Produces `bool CoopWorldData.HasProgress { get; }` (계산 속성, 저장 안 됨 → `[JsonIgnore]`), `bool ICoopWorldStore.HasProgress { get; }`, `void ICoopWorldStore.ResetWorld()` (소스도 끊고 빈 `CoopWorldData`로).

- [ ] 테스트: `HasProgress_FreshWorld_False`, `HasProgress_AnyField_True`(돈 1 / 레벨 0만 있는 강화는 false / 숲 기록 / 플레이 시간), `ResetWorld_ClearsWorldAndProgress`, `ResetWorld_ThenWrite_SavesEmptyWorld`
- [ ] 실패 확인 → 구현 → 통과 → `feat: 세이브 게임 칸만 비우기와 이어할 게 있는지`

### Task 2: 접속 창 처음부터 / 이어하기

**Files:** Modify `Scripts/UI/Views/IConnectView.cs`, `Scripts/UI/ConnectPanel.cs`, `Scripts/Coop/ConnectPresenter.cs`, `Scripts/Editor/TitleSceneBuilder.cs`, `LocalizationTable_01_Default.asset`, `Scenes/TitleScene.unity`(빌더); Test `ConnectPresenterTests.cs`

**Interfaces:** `IConnectView` 추가: `Observable<Unit> OnNewGameClicked`, `OnNewGameConfirmed`, `OnNewGameCancelled`; `void SetHasSave(bool)`(true: 호스트 버튼 글 "Continue" + New Game 보임, false: "Host", New Game 숨김), `void ShowNewGameConfirm()`, `void HideNewGameConfirm()`. `ConnectPresenter(IConnectView, IConnectionService, ICoopSession, ICoopWorldStore, ISaveService)`.

- [ ] 테스트: `Start_WithSave_ShowsContinueAndNewGame`, `Start_WithoutSave_ShowsHostOnly`, `NewGame_ShowsConfirm_DoesNotHost`, `NewGameStart_ResetsSavesAndHosts`(순서: reset → save → host, "Connecting..."), `NewGameCancel_KeepsSave`, `NewGameStart_Twice_HostsOnce`, `Continue_HostsWithoutReset`
- [ ] 실패 확인 → 구현(확인 창은 접속 카드 위 작은 카드, 처음엔 닫힘) → `REROOT/Build Title Scene` → 통과 → `feat: 타이틀 접속 창에 처음부터와 이어하기`

### Task 3: 문서와 확인

- [ ] CLAUDE.md 저장 줄 "No slots and no New/Continue: hosting always continues" → 슬롯은 없고 접속 창에서 Continue / New Game(게임 칸만 비움); ARCHITECTURE·GAME_DESIGN 같은 줄 → `doc: 처음부터와 이어하기 반영`
- [ ] 플레이 확인(말하고 들어감): 세이브 있음 → New Game → Cancel → Continue, New Game → Start → 새 숲, 언어 유지
