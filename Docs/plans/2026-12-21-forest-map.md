# 숲 지도와 남은 나무 숫자 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** M키 숲 지도, HUD "남은 나무" 큰 숫자, 10% 알림을 넣는다.

**Architecture:** 계산(고비 판정, 지도 좌표)은 순수 클래스로 빼서 EditMode 테스트한다. 지도 그림은 `IForest`(모든 컴퓨터에 이미 맞춰진 숲 데이터)로 각자 칠하고 네트워크로 새로 보내는 것은 없다. 창은 Tab 강화창과 같은 방식(뷰 + 발표자 + `ICoopCursor.OpenWindow`), 프리팹은 에디터 메뉴로 만든다.

**Tech Stack:** Unity 6 URP, VContainer, R3, UniTask, NGO, NUnit EditMode.

**Spec:** `Docs/specs/2026-12-21-forest-map-design.md`

## Global Constraints

- `Update`/`FixedUpdate`/`LateUpdate`/`ITickable` 금지. 주기 작업은 R3(`Observable.Interval`, `ThrottleLast`)로.
- 숫자(고비 간격 10%, 알림 3초, 지도 새로 그리기 0.25초, 색)는 ScriptableObject(`ForestMapSettings_01_Default`)에.
- 화면 글은 영어로 쓰고 `LocalizationTable_01_Default`에 한국어를 넣는다: "Trees left {0}" → "남은 나무 {0}", "The forest is {0}% cleared" → "숲의 {0}%를 베었다", "Forest Map (M)" → "숲 지도 (M)", "Felled {0}%" → "벤 비율 {0}%".
- 남은 나무 숫자는 줄여 쓰지 않고 쉼표로 다 쓴다(`N0`).
- 못 찾은 유물은 지도에 안 보인다.
- 커밋은 한국어 `feat:`/`doc:`, 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. 문서는 따로 `doc:` 커밋.

## Review Focus

1. 접속·불러오기 직후 첫 값: 이미 넘은 고비 알림이 뜨면 안 된다 → 작업 1 테스트.
2. 새 게임(벤 수가 줄어듦): 기준을 다시 잡고 알림을 안 띄운다 → 작업 1 테스트.
3. 후반에 1초 수만 그루가 쓰러질 때: 칸 칠하기는 픽셀 하나씩, 화면 올리기는 열려 있을 때 0.25초마다 한 번 → 작업 3.
4. 숲이 새로 깔리거나(`OnSpawned`) 참가 스냅샷이 오면 지도를 처음부터 다시 칠한다 → 작업 3.
5. 지도 밖 좌표(세계수 구역, 숲 바깥 플레이어): 가장자리로 붙여 그린다 → 작업 2 테스트.

---

### Task 1: 고비 판정과 HUD 큰 숫자

**Files:**
- Create: `Scripts/Coop/ForestMilestones.cs`, `Scripts/Data/ForestMapSettings.cs`, `Data/Coop/ForestMapSettings_01_Default.asset`
- Modify: `Scripts/UI/Views/ITreeCountView.cs`, `Scripts/UI/CoopHud.cs`, `Scripts/Coop/ForestCountPresenter.cs`, `Scripts/Coop/CoopLifetimeScope.cs`(설정 등록), `CoopScene.unity`(설정 연결, 나무 글자 크기 키우기), 번역 표
- Test: `Scripts/Editor/Tests/ForestMilestonesTests.cs`

**Interfaces:**
- Produces: `ForestMilestones(int _stepPercent)`, `int? Observe(int _felled, int _total)`(넘은 가장 높은 고비 %, 없으면 null). `ForestMapSettings`: `MilestoneStepPercent`(10), `NoticeSeconds`(3), `RefreshSeconds`(0.25), `StandingNearColor`, `StandingFarColor`, `FelledColor`, `FarDistance`(1000).
- `ITreeCountView`에 `void ShowClearedNotice(int _percent)` 추가.

- [ ] **1. 실패하는 테스트**: `FirstObserve_NoNotice`(첫 값 35% → null), `CrossTen_Returns10`(5% → 12% → 10), `JumpSeveral_ReturnsHighest`(5% → 37% → 30), `SameStep_NoRepeat`(12% → 15% → null), `Decrease_ResetsWithoutNotice`(50% → 0% → null, 다음 11% → 10), `ZeroTotal_NoNotice`.
- [ ] **2. 테스트가 컴파일 오류로 실패하는지 확인**(Unity 새로고침 → 콘솔).
- [ ] **3. `ForestMilestones` 구현**: 마지막으로 본 고비(= felled×100/total을 step으로 내림)를 기억, 커지면 새 고비 반환, 작아지면 기준만 다시 잡음.
- [ ] **4. HUD**: `TREES_FORMAT = "Trees left {0}"`(`_localization.Format`, 숫자 `(_total - _felled).ToString("N0")`), `CLEARED_NOTICE_FORMAT = "The forest is {0}% cleared"`를 가운데 알림 글자칸에 `NoticeSeconds`만큼(알림 종류 하나 추가). 나무 글자 크기를 돈 글자보다 크게(씬 YAML).
- [ ] **5. `ForestCountPresenter`**: `ForestMilestones`로 `TreesFelled`를 보고 고비면 `ShowClearedNotice`.
- [ ] **6. 번역 표 추가, 테스트 전체 통과 확인, 커밋** `feat: HUD에 남은 나무 수를 크게 보이고 10%마다 알림`

### Task 2: 지도 좌표 계산

**Files:**
- Create: `Scripts/Coop/ForestMapCoords.cs`
- Test: `Scripts/Editor/Tests/ForestMapCoordsTests.cs`

**Interfaces:**
- Produces: `static Vector2Int PixelOf(Vector2 _cellCenter, Bounds _area, float _spacing)`(칸 하나 = 픽셀 하나), `static int SizeOf(Bounds _area, float _spacing)`(정사각 한 변 픽셀 수), `static Vector2 NormalizedOf(Vector3 _world, Bounds _area)`(지도 안 0~1, 밖은 0~1로 붙임), `static float YawToMap(float _yawDegrees)`(화살표 회전, 북쪽 = 위).

- [ ] **1. 실패하는 테스트**: 가장 왼쪽 아래 칸 → (0,0), 가장 오른쪽 위 칸 → (size-1,size-1), 가운데 (0,0) → (0.5,0.5), 숲 밖 (area 너비 2배) → 1로 붙음, yaw 90 → 지도 -90(시계 방향 회전).
- [ ] **2. 실패 확인, 3. 구현, 4. 통과 확인, 5. 커밋** `feat: 숲 지도 좌표 계산`

### Task 3: 지도 창(그림·표시·M키)

**Files:**
- Create: `Scripts/UI/Views/IForestMapView.cs`, `Scripts/UI/ForestMapPanel.cs`, `Scripts/Coop/ForestMapPainter.cs`, `Scripts/Coop/ForestMapPresenter.cs`, `Scripts/Editor/ForestMapPanelBuilder.cs`(메뉴 `REROOT/Coop/Build Forest Map`, 프리팹 `Prefabs/UI/ForestMapPanel`, 씬에 놓고 `CoopLifetimeScope`에 연결)
- Modify: `Scripts/Coop/CoopLifetimeScope.cs`, `CoopScene.unity`, 번역 표

**Interfaces:**
- Consumes: 작업 1 `ForestMapSettings`, 작업 2 `ForestMapCoords`.
- Produces:
  - `IForestMapView`: `Observable<Unit> OnToggleRequested`(M), `OnCancelRequested`(ESC), `void Show()`, `void Hide()`, `void SetMap(Texture2D _map)`, `void SetStats(float _felledPercent, int _treesLeft)`, `void SetMarkers(Vector2 _grinder, Vector2 _worldTree, Vector2 _me, float _meYaw, IReadOnlyList<Vector2> _others, IReadOnlyList<Vector2> _relics)`(모두 0~1 지도 좌표).
  - `ForestMapPainter(IForest _forest, ForestMapSettings _settings)`: `Texture2D Texture`, `void PaintAll()`(모든 칸: 없는 칸 투명, 서 있으면 가운데 거리로 `StandingNearColor`→`StandingFarColor`, 쓰러졌으면 `FelledColor`), `void PaintFelled(int _index)`(픽셀 하나만), `void Upload()`(Apply), `IReadOnlyList<int> FoundRelics`(쓰러진 유물 번호).

- [ ] **1. Painter**: `OnSpawned`마다 `PaintAll`, `OnTreeFelled`마다 `PaintFelled`(유물이면 `FoundRelics`에 추가). 텍스처는 `TextureFormat.RGBA32`, `FilterMode.Point`, 밉맵 없음.
- [ ] **2. Presenter**(엔트리 포인트): M으로 열고 닫기(`ICoopCursor.OpenWindow` / `CloseWindow`, 내 플레이어가 없으면 안 열림·없어지면 닫힘, Tab 강화창 발표자와 같은 방식). 열려 있는 동안만 `RefreshSeconds`마다 `Upload` + 표시 갱신. 다른 플레이어는 `NetworkManager.SpawnManager.SpawnedObjectsList`의 `CoopPlayer`(내 것 빼고), 세계수는 `WorldTreeView.transform.position`(등록 때 `WithParameter`), 분쇄기는 숲 가운데(0,0).
- [ ] **3. View + 빌더 메뉴**: 가운데 큰 정사각 `RawImage`(지도), 제목 "Forest Map (M)", 아래 "Felled {0}%"(소수 한 자리) · "Trees left {0}"(N0), 표시(분쇄기 흰 네모, 세계수 보라 별, 나 노란 화살표, 다른 사람 하늘색 점, 유물 씨앗 아이콘 `RelicHud`의 씨앗 그림). 입력은 `InputAction("ToggleForestMap", Button, "<Keyboard>/m")`·ESC(강화창 패널과 같은 방식).
- [ ] **4. 메뉴 실행해 프리팹·씬 만들기, 번역 표, 테스트 전체·콘솔 오류 없음 확인, 커밋** `feat: M키 숲 지도`

### Task 4: 문서와 확인

- [ ] `Docs/ARCHITECTURE.md`(새 클래스 표, 등록), `CLAUDE.md` UI·트리 줄(숲 지도 한 줄), `Docs/GAME_DESIGN.md`(조작 M, HUD 남은 나무, 10% 알림). 커밋 `doc: 숲 지도와 남은 나무 숫자 반영`.
- [ ] 개발 메뉴 `REROOT/Dev/Save/Forest 25%`로 세이브를 만들어 플레이 확인을 부탁한다(플레이 모드 들어가기 전에 알림).
