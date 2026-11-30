# 강화 스킬트리 구현 계획

> **에이전트용:** superpowers:executing-plans(또는 subagent-driven-development)로 작업 단위로 진행한다. 단계는 체크박스(`- [ ]`)로 표시한다.

**목표:** 결과 창 다음에 스킬트리 강화 화면을 넣고, Ending 노드를 사면 엔딩 씬으로 넘어가게 한다.

**구조:** 선행 관계·엔딩 지정은 데이터(`UpgradeData`, `UpgradeCatalog`)에, 열림 판정은 기존 `UpgradeService`에 추가한다. 노드 위치는 UI 프리팹에 직접 배치하고, 화면은 뷰 인터페이스로 `UpgradeState`(프레젠터 역할)와 연결한다.

**기술:** Unity 6000.3, VContainer, R3, UniTask, DOTween, uGUI + TextMeshPro, Unity Test Framework 1.6(EditMode, NUnit).

**설계서:** [Docs/specs/2026-11-30-upgrade-tree-design.md](../specs/2026-11-30-upgrade-tree-design.md)

## 공통 규칙

- 브랜치 `feat/upgrade-tree` (dev에서). 커밋은 `feat:` / `doc:` 한글, 작업 하나에 커밋 하나.
- 필드·지역 변수·매개변수 `_camelCase`, 생성자는 `this._x = _x`.
- `Update`/`FixedUpdate`/`LateUpdate`/`ITickable` 금지. 입력은 이벤트, 값 변화는 R3, 연출은 DOTween.
- 다른 스크립트는 인터페이스로 주입받는다. 싱글톤·`FindObjectOfType` 금지.
- UI 문구는 영어. 주석은 한국어.
- 테스트는 `Assets/_Project/Scripts/Editor/Tests/`(Assembly-CSharp-Editor, NUnit 참조됨). 실행: Unity Test Runner → EditMode → Run All.
- 오프라인 컴파일 확인: `dotnet build Assembly-CSharp.csproj -nologo -v q -clp:NoSummary -o <스크래치패드>/build` (Editor csproj도 같게). 새 파일은 Unity가 csproj를 다시 만든 뒤에 잡힌다.
- 커밋하지 않는 것: `ProjectSettings`(Task 6의 별도 커밋만 예외), `Art/Varco/`, `Assets/Plugins/`, `Assets/Plugins.meta`, `Assets/Resources/`.

## 검토 포인트

1. **선행 조건이 생기기 전 세이브:** Wide Swing은 샀는데 Endurance는 안 산 세이브 → 산 노드는 열림 여부와 상관없이 `Owned`/`Maxed`로 보여야 한다. (Task 3 테스트)
2. **`_endingUpgrade`가 비어 있음:** 오류 없이 엔딩 기능만 꺼진다. (Task 3 테스트)
3. **엔딩 확정 연타·로딩 중 클릭:** 씬 전환이 한 번만 일어나고 그 뒤 클릭은 무시된다. (Task 4, `_isEnding` 플래그)
4. **드래그·줌으로 트리를 화면 밖으로 잃어버림:** 이동 범위와 줌 범위를 제한한다. (Task 3 수동 확인)
5. **화면이 열린 동안 나무 수 변화:** `IWallet.Wood` 구독으로 모든 노드를 다시 그린다. (Task 4)

---

### Task 1: 선행 강화와 열림 판정

**파일:**
- 수정: `Assets/_Project/Scripts/Data/UpgradeData.cs`, `Assets/_Project/Scripts/Data/UpgradeCatalog.cs`
- 수정: `Assets/_Project/Scripts/Core/Interfaces/IUpgradeService.cs`, `Assets/_Project/Scripts/Upgrade/UpgradeService.cs`
- 테스트: `Assets/_Project/Scripts/Editor/Tests/UpgradeServiceTests.cs`

**인터페이스:**
- 만드는 것:
  - `UpgradeData.Prerequisites : IReadOnlyList<UpgradeData>` (`[SerializeField] UpgradeData[] _prerequisites`, 툴팁 "모두 1레벨 이상 사야 열린다")
  - `UpgradeCatalog.EndingUpgrade : UpgradeData` (`[SerializeField] UpgradeData _endingUpgrade`)
  - `IUpgradeService.IsUnlocked(UpgradeData _upgrade) : bool`
  - `CanPurchase`가 `IsUnlocked`도 확인

- [ ] **1단계: 실패하는 테스트 작성.** `UpgradeData`는 `ScriptableObject.CreateInstance` 후 `SerializedObject`로 `_id`, `_maxLevel`, `_baseCost`, `_costGrowth`, `_prerequisites`를 채운다. 같은 파일에 `FakeWallet : IWallet`(`ReactiveProperty<int>`).
  - `IsUnlocked_NoPrerequisites_True`
  - `IsUnlocked_PrerequisiteNotBought_False`
  - `IsUnlocked_OneOfTwoBought_False` / `IsUnlocked_AllBought_True`
  - `CanPurchase_LockedWithEnoughWood_False`
  - `TryPurchase_Locked_DoesNotSpendWood` (나무 1000 그대로, 레벨 0 그대로)
- [ ] **2단계: Test Runner에서 실패 확인** (컴파일 오류: `IsUnlocked` 없음).
- [ ] **3단계: 구현.** `IsUnlocked`: null이면 false, 선행 목록이 null/빈 배열이면 true, 아니면 모든 선행(null 항목은 건너뜀)의 `GetLevel >= 1`.
- [ ] **4단계: 테스트 통과 확인.**
- [ ] **5단계: 커밋** `feat: 강화 선행 조건과 열림 판정 추가`

### Task 2: 강화 트리 검사기

**파일:**
- 만들기: `Assets/_Project/Scripts/Editor/UpgradeTreeValidator.cs`
- 테스트: `Assets/_Project/Scripts/Editor/Tests/UpgradeTreeValidatorTests.cs`

**인터페이스:**
- 만드는 것: `static IReadOnlyList<string> UpgradeTreeValidator.Validate(UpgradeCatalog _catalog, IReadOnlyList<UpgradeData> _nodes)` — 문제마다 한 줄(영어 아니어도 됨, 한국어 메시지).
- 메뉴 `REROOT/Validate Upgrade Tree`: `AssetDatabase`로 `UpgradeCatalog_01_Default`와 프리팹 `Prefabs/UI/UpgradeTreePanel`을 불러와 프리팹의 `UpgradeNodeView.Data`들로 `Validate`를 돌리고 결과를 `Debug.LogWarning`(없으면 `Debug.Log("문제 없음")`). Task 3 전에는 노드 목록을 빈 배열로 둔다.

- [ ] **1단계: 실패하는 테스트 작성.** 각각 해당 문구를 포함한 경고 1개 이상:
  - `MissingNode` (카탈로그에 있는데 노드 없음)
  - `NodeNotInCatalog`
  - `DuplicateNode` (같은 데이터 노드 2개)
  - `PrerequisiteCycle` (A→B→A)
  - `EndingNotInList` (`EndingUpgrade`가 `Upgrades`에 없음)
  - `EndingMaxLevelNotOne`
  - `ValidTree_NoWarnings`
- [ ] **2단계: 실패 확인.**
- [ ] **3단계: 구현.** 순환은 선행 관계 DFS(방문 중/완료 표시).
- [ ] **4단계: 통과 확인.**
- [ ] **5단계: 커밋** `feat: 강화 트리 검사 메뉴 추가`

### Task 3: 노드 상태 계산과 강화 화면 뷰

**파일:**
- 만들기: `Assets/_Project/Scripts/Upgrade/UpgradeNodeState.cs` — `enum { Hidden, Affordable, TooExpensive, Owned, Maxed }`
- 만들기: `Assets/_Project/Scripts/Upgrade/UpgradeNodeStateResolver.cs`
- 만들기: `Assets/_Project/Scripts/UI/Views/IUpgradeTreeView.cs`
- 만들기: `Assets/_Project/Scripts/UI/UpgradeTreePanel.cs`, `Assets/_Project/Scripts/UI/UpgradeNodeView.cs`
- 만들기: `Assets/_Project/Prefabs/UI/UpgradeTreePanel.prefab` (노드 프리팹 `UpgradeNode.prefab` 포함)
- 테스트: `Assets/_Project/Scripts/Editor/Tests/UpgradeNodeStateResolverTests.cs`

**인터페이스:**
- 만드는 것:
  - `static UpgradeNodeState UpgradeNodeStateResolver.Resolve(IUpgradeService _upgrades, UpgradeData _upgrade, int _wood)`
    - 최대 레벨 → `Maxed`; 레벨 ≥ 1 → `Owned` (열림 여부 무시); 안 열림 → `Hidden`; 비용 ≤ 나무 → `Affordable`; 아니면 `TooExpensive`.
  - `IUpgradeTreeView`:
    ```csharp
    Observable<UpgradeData> OnNodeClicked { get; }
    Observable<Unit> OnStartClicked { get; }
    Observable<Unit> OnEndingConfirmed { get; }
    Observable<Unit> OnEndingCanceled { get; }
    void Show();
    void Hide();
    void SetWood(int _wood);
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost);
    void PlayPurchased(UpgradeData _upgrade);
    void PlayRejected(UpgradeData _upgrade);
    void ShowEndingConfirm();
    void HideEndingConfirm();
    ```
  - `UpgradeNodeView.Data : UpgradeData` (`[SerializeField]`), `Observable<UpgradeData> OnClicked`, hover 시작·끝 알림.

- [ ] **1단계: 실패하는 테스트** (Task 1의 `FakeWallet`/데이터 생성 도우미를 `Editor/Tests/UpgradeTestUtil.cs`로 옮겨 같이 쓴다):
  - `Resolve_Maxed`, `Resolve_OwnedEvenIfLocked`(선행 미구매인데 레벨 2 세이브 → `Owned`), `Resolve_LockedHidden`, `Resolve_Affordable`, `Resolve_TooExpensive`
- [ ] **2단계: 실패 확인.**
- [ ] **3단계: `UpgradeNodeStateResolver` 구현, 테스트 통과 확인.**
- [ ] **4단계: 뷰 구현.**
  - `UpgradeTreePanel`: `Awake`에서 자식 `UpgradeNodeView`를 모아 데이터 → 노드 사전을 만들고, 선행 관계마다 연결선(늘린 `Image`, 노드 사이 회전)을 노드 아래 레이어에 만든다. 연결선은 양 끝 노드가 모두 `Hidden`이 아닐 때만 보인다.
  - 이동: `ScrollRect`(콘텐츠 = 트리 루트, 이동 범위 제한). 줌: Input System `<Mouse>/scroll` 액션 `performed`에서 콘텐츠 `localScale`을 `_minZoom`~`_maxZoom`(인스펙터)으로 제한.
  - 툴팁: 노드 hover 시 이름, 설명, `Lv n/max`, 다음 비용(MAX면 비용 대신 `MAX`).
  - 연출: 구매 `DOPunchScale`, 거절 `DOShakeAnchorPos`, 패널 열 때 `CanvasGroup.DOFade`. 트윈은 `OnDisable`에서 `DOKill`.
  - 확인 창: "End your journey?" + `Yes` / `No`.
  - 상단 `Wood {n}`, 오른쪽 아래 `Start`.
- [ ] **5단계: 프리팹 만들기** (Unity 에디터). 노드 5개 배치: Sharp Axe(뿌리) → Swift Swing, Endurance → Wide Swing(선행 둘 다) → Ending. `REROOT/Validate Upgrade Tree`가 Task 4의 데이터 연결 후 "문제 없음"을 내야 한다.
- [ ] **6단계: 컴파일 확인, 커밋** `feat: 강화 트리 화면 뷰와 노드 상태 계산 추가`

### Task 4: UpgradeState와 흐름 연결, 데이터

**파일:**
- 만들기: `Assets/_Project/Scripts/Core/GameFlow/UpgradeState.cs`
- 수정: `Assets/_Project/Scripts/Core/GameFlow/ResultState.cs` (Continue → `UpgradeState`, 주석 갱신)
- 수정: `Assets/_Project/Scripts/Core/GameLifetimeScope.cs` (`[SerializeField] UpgradeTreePanel _upgradeTreePanel`, `Register<UpgradeState>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf()`, `RegisterComponent(_upgradeTreePanel).AsImplementedInterfaces()`)
- 만들기: `Assets/_Project/Data/Upgrades/Upgrade_05_Ending.asset` (`_id: ending`, `_displayName: Ending`, `_maxLevel: 1`, `_baseCost: 2000`, 효과 없음)
- 수정: 강화 에셋 선행 연결, `UpgradeCatalog_01_Default`(목록 끝에 Ending, `_endingUpgrade` = Ending)
- 수정: `GameScene` (패널 인스턴스, 처음엔 꺼 둠, `GameLifetimeScope` 연결)

**인터페이스:**
- 쓰는 것: Task 1 `IsUnlocked`/`UpgradeCatalog.EndingUpgrade`, Task 3 `IUpgradeTreeView`, `UpgradeNodeStateResolver`.
- `UpgradeState(IUpgradeService, IWallet, UpgradeCatalog, IUpgradeTreeView, ISceneLoader)`

- [ ] **1단계: `UpgradeState` 구현.**
  - `Enter`: `_isEnding = false`, `Show()`, 모든 카탈로그 강화 `Refresh`, `Wood` 구독(→ `SetWood` + 전체 `Refresh`), `OnLevelChanged` 구독(→ 전체 `Refresh`), 클릭·Start·확인·취소 구독을 `CompositeDisposable`에 담는다.
  - 노드 클릭 (`_isEnding`이면 무시):
    - 엔딩이고 최대 레벨 → `StartEnding()` (다시 보기, 확인 창 없음)
    - 엔딩이고 `CanPurchase` → `ShowEndingConfirm()`
    - 엔딩 아님, `TryPurchase` 성공 → `PlayPurchased`, 실패 → `PlayRejected`
  - 확인 → `HideEndingConfirm()`, `TryPurchase` 성공이면 `StartEnding()`, 실패면 `PlayRejected`. 취소 → `HideEndingConfirm()`.
  - `StartEnding()`: `_isEnding = true`, `_sceneLoader.LoadAsync(SceneId.Ending).Forget()`.
  - Start → `_owner.ChangeState<ForestState>()`.
  - `Exit`: 구독 해제, `HideEndingConfirm()`, `Hide()`.
  - 엔딩 판정은 `_catalog.EndingUpgrade != null && _upgrade == _catalog.EndingUpgrade`.
- [ ] **2단계: `ResultState`, `GameLifetimeScope` 수정, 데이터·씬 연결** (Unity 에디터).
- [ ] **3단계: 확인.** 컴파일, Unity 콘솔 오류 없음, `REROOT/Validate Upgrade Tree` → "문제 없음", EditMode 테스트 전부 통과.
- [ ] **4단계: 커밋** `feat: 강화 단계를 게임 흐름에 연결하고 예시 트리 구성`

### Task 5: 구매 소리

**파일:**
- 수정: `Assets/_Project/Scripts/Audio/SoundId.cs` (맨 뒤에 `UpgradeBuy`)
- 수정: `Assets/_Project/Scripts/Audio/AudioManager.cs` (`IUpgradeService` 주입, `OnLevelChanged` → `PlaySfx(SoundId.UpgradeBuy)`)

- [ ] **1단계: 구현.** `SoundLibrary`에 항목이 없으면 기존 `TryGetSfx`가 false라 조용히 넘어가는지 `AudioPlayer.PlaySfx`를 읽어 확인한다. 아니면 그 경로만 막는다.
- [ ] **2단계: 컴파일 확인, 커밋** `feat: 강화 구매 효과음 자리 추가`

### Task 6: 엔딩 씬과 빌드 설정

**파일:**
- 만들기: `Assets/_Project/Scripts/UI/Views/IEndingView.cs` — `Observable<Unit> OnBackClicked`, `Observable<Unit> OnQuitClicked`
- 만들기: `Assets/_Project/Scripts/UI/EndingPanel.cs` (뷰, "The End", `Back to Forest`, `Quit`)
- 만들기: `Assets/_Project/Scripts/Core/Managers/EndingFlow.cs` — `IStartable, IDisposable`; Back → `ISceneLoader.LoadAsync(SceneId.Game).Forget()`, Quit → `Application.Quit()` (에디터에서는 `EditorApplication.isPlaying = false`를 `#if UNITY_EDITOR`로)
- 만들기: `Assets/_Project/Scripts/Core/EndingLifetimeScope.cs` — `RegisterComponent(_endingPanel).AsImplementedInterfaces()`, `RegisterEntryPoint<EndingFlow>()`
- 만들기: `Assets/_Project/Scenes/EndingScene.unity` (카메라, Canvas, EventSystem, 패널, 스코프)
- 수정(별도 커밋): `ProjectSettings/EditorBuildSettings.asset` — `GameScene`(0), `EndingScene`(1), `SampleScene` 제거

- [ ] **1단계: 스크립트·씬 만들기,** `EndingLifetimeScope`가 Root를 부모로 잡는지(`VContainerSettings`) 확인.
- [ ] **2단계: 커밋** `feat: 임시 엔딩 씬 추가`
- [ ] **3단계: Build Settings 수정, 커밋** `feat: 빌드 설정에 GameScene·EndingScene 등록` (이 파일 하나만)

### Task 7: 문서

**파일:**
- 수정: `Docs/ARCHITECTURE.md` — 흐름 `ForestState → ResultState → UpgradeState → ForestState`, `UpgradeState` 설명, 뷰 목록에 `UpgradeTreePanel`(`IUpgradeTreeView`), `EndingPanel`(`IEndingView`), 씬별 스코프에 `EndingLifetimeScope`, "새 강화" 항목에 "트리 프리팹에 노드 배치 + 선행 지정 + 검사 메뉴" 추가, 예정 문구 제거.
- 수정: `Docs/CODE_CONVENTION.md` — 폴더 트리에 `Scripts/Editor/`(검사기, `Tests/`), `Prefabs/UI/`, `Upgrade/`의 새 파일.
- 수정: `CLAUDE.md` — Scenes 줄(`GameScene`, `EndingScene` 있음), "New upgrade" 줄에 노드 배치 추가, 표의 UI/Game phase 줄은 그대로.
- 설계서와 이 계획서.

- [ ] **1단계: 수정 후 이름이 실제 코드와 맞는지 grep으로 확인.**
- [ ] **2단계: 커밋** `doc: 강화 스킬트리와 엔딩 씬 문서 반영`

### Task 8: 전체 확인

- [ ] 오프라인 빌드 두 개 모두 오류 0.
- [ ] Unity 콘솔 오류 0, EditMode 테스트 전부 통과, 검사 메뉴 "문제 없음".
- [ ] **플레이 테스트(사용자에게 미리 알림):** 숲 → 결과 → Continue → 강화 화면 → Sharp Axe 구매 시 Swift Swing·Endurance 등장 → 나무 부족 노드 흔들림 → Start로 숲 복귀 → (나무를 넣어서) Ending 확인 창 No/Yes → 엔딩 씬 → Back to Forest → 강화 화면에서 Ending(MAX) 누르면 바로 엔딩.
