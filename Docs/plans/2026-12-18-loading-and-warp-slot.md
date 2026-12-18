# 로딩 화면 조작키 안내와 순간이동 칸 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 접속해서 게임이 준비될 때까지 각자 화면에 조작키 로딩 화면을 띄우고, 목재 순간이동(Q)을 HUD 왼쪽 아래 칸(시계 방향으로 밝아지는 쿨타임)으로 보여 준다.

**Architecture:** Root에 순수 `LoadingGate`(`ILoadingGate`)와 DontDestroyOnLoad 로딩 화면 뷰, 그 둘을 잇는 `LoadingScreenPresenter`. 접속되면(`IConnectionService.OnConnected`) 열고, 협동 씬의 `CoopLoadingReporter`가 로컬 플레이어 생성과 숲 동기화(`NetworkForest.IsSynced`)를 알리면 닫는다. 끊기면 닫는다. 순간이동 칸은 `CoopHud.SetWarp`에 덮개 비율을 더하고, 비율은 순수 `WarpSlotMath`로 센다.

**Tech Stack:** Unity 6000.3, VContainer, R3, NGO, TextMeshPro, uGUI(Image Filled Radial360).

**Spec:** `Docs/specs/2026-12-18-loading-and-warp-slot-design.md`

## Global Constraints

- 글자는 영어로 쓰고 `LocalizationTable_01_Default`에 한국어(고정 글자는 `LocalizedText`).
- `Update`/`LateUpdate` 금지: R3 `Observable.Interval`/구독으로.
- 화면에 보이는 조작키: Move `WASD` / Look `Mouse` / Chop `Left Click` / Jump `Space` / Upgrades `Tab` / Menu `Esc`. E·Q는 넣지 않는다.
- 로딩 화면은 로딩 중에만(최소 시간·키 누르기 없음).
- 새 Root 등록은 `RootLifetimeScope`, 씬 등록은 `CoopLifetimeScope`. 새 시스템 금지(Rule #1): 기존 접속·씬 흐름에 붙인다.

## Review Focus

1. 참가자가 받은 숲 스냅샷이 깨진 경우(`TryUnpack` 실패) — 로딩 화면이 영원히 남으면 안 된다: 실패해도 `IsSynced`를 true로.
2. 접속됐다가 협동 씬에 들어가기 전에 끊김 — 로딩 화면이 닫히고 접속 창의 이유가 보여야 한다(`Cancel`).
3. 로컬 플레이어가 숲보다 먼저/나중에 준비 — 순서와 상관없이 둘 다 되면 닫힌다.
4. REROOT로 seed가 바뀌어 스냅샷을 다시 받을 때 — 이미 닫힌 로딩 화면이 다시 열리면 안 된다(`Begin`은 접속 때만).
5. 쿨타임 중 순간이동 칸 비율이 0~1 밖으로(시계 어긋남, 길이 0) — 잘라서 0~1.

---

### Task 1: LoadingGate (순수)

**Files:**
- Create: `Assets/_Project/Scripts/Core/Loading/ILoadingGate.cs`, `Assets/_Project/Scripts/Core/Loading/LoadingGate.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/LoadingGateTests.cs`

**Interfaces:**
- Produces: `ILoadingGate { ReadOnlyReactiveProperty<bool> IsVisible; void Begin(); void ReportPlayerReady(); void ReportForestReady(); void Cancel(); }` — `Begin`은 두 준비를 지우고 보이게, 둘 다 오면 숨김, `Cancel`은 숨김. `LoadingGate : ILoadingGate, IDisposable`.

- [ ] **Step 1: 실패하는 테스트**: `Begin_ShowsUntilBothReady`(Begin → true, Player → true, Forest → false), `ReadyOrder_DoesNotMatter`(Forest 먼저), `Cancel_Hides`, `ReadyWithoutBegin_StaysHidden`(Begin 없이 준비 보고 → false, Review Focus 4), `Begin_ClearsOldReady`(Begin·둘 다 준비·Begin → 다시 true).
- [ ] **Step 2: 실행해 실패 확인** (컴파일 오류).
- [ ] **Step 3: `LoadingGate` 구현** — `ReactiveProperty<bool>`과 bool 두 개.
- [ ] **Step 4: 테스트 통과 확인.**
- [ ] **Step 5: 커밋** `feat: 로딩 화면을 열고 닫는 LoadingGate`

### Task 2: 로딩 화면 뷰·프리팹·Root 연결

**Files:**
- Create: `Scripts/UI/Views/ILoadingScreenView.cs`(`void SetVisible(bool)`), `Scripts/UI/LoadingScreenView.cs`(MonoBehaviour, `CanvasGroup` 켜고 끔, `LocalizedText.BindAll`), `Scripts/Core/Loading/LoadingScreenPresenter.cs`(Root entry point: `OnConnected` → `Begin`, `OnDisconnected` → `Cancel`, `IsVisible` → `SetVisible`), `Scripts/Editor/LoadingScreenBuilder.cs`(메뉴 `REROOT/Build Loading Screen` → `Prefabs/UI/LoadingScreen.prefab`: 전체 화면 어두운 배경, 가운데 "Loading..." 제목, 아래 조작키 6줄 표(키 / 할 일), 정렬 순서는 모든 화면 위)
- Modify: `Scripts/Core/RootLifetimeScope.cs`(`LoadingGate` Singleton `AsImplementedInterfaces`, 로딩 화면 프리팹 `RegisterComponentInNewPrefab(...).DontDestroyOnLoad().As<ILoadingScreenView>()`, `RegisterEntryPoint<LoadingScreenPresenter>()`), `Prefabs/Core/RootLifetimeScope.prefab`(프리팹 칸), `Data/Localization/LocalizationTable_01_Default.asset`
- Test: `Editor/Tests/LoadingScreenPresenterTests.cs`

**Interfaces:**
- Consumes: Task 1 `ILoadingGate`, `IConnectionService.OnConnected`/`OnDisconnected`.
- Produces: Root의 `ILoadingGate`(씬 scope에서 주입 가능).

- [ ] **Step 1: 실패하는 테스트**: 가짜 접속·가짜 뷰로 `Connected_ShowsView`, `Disconnected_HidesView`.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 뷰·프레젠터·빌더 구현, 빌더 실행, Root 등록·프리팹 연결.** 한국어 항목: Loading... 불러오는 중..., Move 이동, Look 둘러보기, Chop 베기, Jump 점프, Upgrades 강화, Menu 메뉴, Left Click 왼쪽 클릭, Mouse 마우스, Space 스페이스.
- [ ] **Step 4: 테스트 통과, 콘솔 오류 0.**
- [ ] **Step 5: 커밋** `feat: 접속 중 조작키 로딩 화면`

### Task 3: 협동 씬 준비 신호

**Files:**
- Modify: `Scripts/Coop/NetworkForest.cs` — `public ReadOnlyReactiveProperty<bool> IsSynced`: 서버는 `OnNetworkSpawn` 끝에 true, 참가자는 스냅샷을 적용했거나 깨져서 버린 뒤 true(Review Focus 1), 디스폰 때 false.
- Create: `Scripts/Coop/CoopLoadingReporter.cs`(entry point: `ILocalPlayer.Player` null 아님 → `ReportPlayerReady`, `NetworkForest.IsSynced` true → `ReportForestReady`)
- Modify: `Scripts/Coop/CoopLifetimeScope.cs`(`RegisterEntryPoint<CoopLoadingReporter>()`)

**Interfaces:**
- Consumes: Task 1 `ILoadingGate`, `ILocalPlayer`, `NetworkForest`.

- [ ] **Step 1: 구현**(네트워크 클래스라 EditMode 테스트 없음; 순서·Begin 규칙은 Task 1 테스트가 맡음).
- [ ] **Step 2: 컴파일, 테스트 전체 통과, 콘솔 오류 0.**
- [ ] **Step 3: 커밋** `feat: 플레이어와 숲이 준비되면 로딩 화면 닫기`
- [ ] **Step 4: 플레이 확인(사용자에게 먼저 알림):** 호스트·참가자 각자 로딩 화면이 떴다가 사라지는지.

### Task 4: 순간이동 칸

**Files:**
- Create: `Scripts/Coop/WarpSlotMath.cs` — `public static float Shade(double _now, double _readyAt, double _duration)`: 남은 비율(0~1, 0이면 다 밝음), 길이 ≤ 0이면 0, 밖은 잘라냄(Review Focus 5).
- Modify: `Scripts/UI/Views/ICoopHudView.cs`·`Scripts/UI/CoopHud.cs` — `SetWarp(bool _isVisible, int _secondsLeft, float _shade)`; `_warpText` 대신 칸(`_warpSlot` 루트, `_warpShade` Image Filled Radial360 시계 방향 위 기준, 남은 초 TMP, "Q" TMP). 남은 초는 0이면 숨김.
- Modify: `Scripts/Coop/CoopHudPresenter.cs` — `ReadyAtView`가 바뀔 때 길이 = 준비 시각 − 지금 서버 시각을 잡아 두고, 0.05초마다 `Shade`·남은 초를 보낸다(`WARP_REFRESH_SECONDS` 0.05).
- 씬: `CoopScene`의 HUD에 칸을 만들어 연결(에디터 코드), 아이콘은 `Art/Varco/Icons/Icon_41_WoodWarp.png`. 위치 왼쪽 아래.
- Test: `Editor/Tests/WarpSlotMathTests.cs`, 기존 HUD 프레젠터 테스트의 `SetWarp` 맞추기.

- [ ] **Step 1: 실패하는 테스트**: `Shade_Start_IsOne`(now 0, readyAt 10, duration 10 → 1), `Shade_Half`(5 → 0.5), `Shade_Ready_IsZero`(12 → 0), `Shade_ZeroDuration_IsZero`, `Shade_ClockBehind_ClampsToOne`(now −5 → 1).
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현, 씬 칸 만들기, 옛 `WARP_READY`/쿨타임 문구는 칸에 맞게 정리(쓰지 않는 표 항목 삭제).**
- [ ] **Step 4: 테스트 전체 통과, 콘솔 오류 0, HUD 렌더로 칸 확인.**
- [ ] **Step 5: 커밋** `feat: 목재 순간이동 쿨타임 칸`

### Task 5: 문서

- [ ] ARCHITECTURE(LoadingGate·LoadingScreenPresenter·CoopLoadingReporter·WarpSlotMath), GAME_DESIGN(로딩 화면, 순간이동 칸), CLAUDE.md 표에 로딩 화면 한 줄. 커밋 `doc: 로딩 화면과 순간이동 칸 반영`
