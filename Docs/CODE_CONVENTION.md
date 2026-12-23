# 코드 컨벤션

## 이름 규칙

| 대상 | 규칙 | 예시 |
|---|---|---|
| 클래스, 구조체, 열거형, 인터페이스 | PascalCase (인터페이스는 `I` 접두사) | `TreeSpawner`, `IDamageable` |
| 메서드, 프로퍼티, 이벤트 | PascalCase | `TakeDamage()`, `MaxHp` |
| 필드, 지역 변수, 매개변수 | `_camelCase` | `_moveSpeed`, `_spawnPosition`, `_damage` |
| 상수 (`const`, `static readonly` 상수 값) | UPPER_SNAKE_CASE | `MAX_STAGE`, `DEFAULT_SESSION_TIME` |
| 열거형 값 | PascalCase | `TreeState.Falling` |
| 비동기 메서드 | `Async` 접미사 | `PlayFallAsync()` |

- 외부에 값을 보여줄 때는 public 필드 대신 프로퍼티를 쓴다.
  ```csharp
  [SerializeField] private int _maxHp = 10;
  public int MaxHp => _maxHp;
  ```
- 약어도 단어로 취급한다: `UiPanel`, `HpBar` (`UIPanel`, `HPBar` 아님).
- 철자를 확인한다. 이름은 나중에 바꾸기 번거롭다.

## 파일과 폴더

- 파일 하나에 최상위 타입 하나. 파일 이름은 타입 이름과 같게 한다.
- 클래스 사이의 의존 구조(매니저, 인터페이스, VContainer 등록)는 [ARCHITECTURE.md](ARCHITECTURE.md)를 따른다.
- 우리 프로젝트 에셋은 모두 `Assets/_Project/` 아래에 둔다. 외부 에셋과 패키지는 그 밖에 둔다.

```
Assets/_Project/
├─ Scripts/
│  ├─ Core/       공용 뼈대 (Interfaces/, Localization/, Wallet, SettingsService, RootLifetimeScope)
│  │  ├─ Save/      세이브 (SaveData, SaveService, AutoSaveManager)
│  │  ├─ Scenes/    씬 전환 (SceneId, SceneLoader)
│  │  └─ Stats/     강화가 바꾸는 수치 (StatType, StatService)
│  ├─ Player/     타격 계산 공용 (PlayerHit, DamageHit, CriticalHit, DamageableQuery)
│  ├─ Title/      메인 화면(TitleScene) 조립·흐름 (TitleLifetimeScope, TitlePresenter, ApplicationQuitter)
│  ├─ Coop/       협동 모드(CoopScene): 접속, 1인칭 플레이어, 가방, 분쇄기, 목재 조각, 숲 동기화 (새 협동 스크립트는 여기에)
│  │  └─ Crew/   일꾼(고용 AI 나무꾼)
│  ├─ Tree/       나무, 나무 스폰
│  ├─ Upgrade/    강화 레벨·구매·열림 (UpgradeService), 노드 상태 (UpgradeNodeState, UpgradeNodeStateResolver)
│  ├─ UI/         협동 HUD·강화창(탭·카드 UpgradeCardGrid)·씨앗 HUD(RelicHudView)·강화 트리(UpgradeTreeView, 지금 안 씀)·나가기, 메인 화면·설정·접속 창, 강화 노드 (Views/에 뷰 인터페이스)
│  ├─ Audio/      소리 재생 (AudioPlayer, SoundId, MusicId)
│  ├─ Data/       ScriptableObject 정의 (UpgradeData, UpgradeCatalog 포함)
│  └─ Editor/     에디터 전용 (강화 트리 검사기와 메뉴, 협동 강화창·씨앗 HUD·메인 화면 씬 만들기 메뉴와 공용 UI 도우미 EditorUiFactory, Tests/에 EditMode 테스트)
├─ Data/          ScriptableObject 에셋 (Coop/, Trees/, Stages/, Player/, Audio/, Localization/, Upgrades/(협동 강화는 Upgrades/Coop/, 씨앗 강화는 Upgrades/Coop/Seed/) ...)
├─ Animations/    Player/ (플레이어 애니메이터 PlayerAnimator, 베기·도끼 들기·손 쥐기 클립, 상체·팔 마스크)
├─ Prefabs/       Coop/, Trees/, UI/(CoopUpgradePanel, UpgradeNode, UpgradeLine), Core/(RootLifetimeScope, NetworkManager) ...
├─ Scenes/
├─ Input/
├─ Settings/      VContainerSettings
├─ Art/           Materials/ (직접 만든 임시 머티리얼 등), UI/ (직접 그린 UI 스프라이트: 둥근 카드, 테두리, 아이콘)
│  └─ Varco/      VARCO로 생성했거나 외부에서 가져온 모델·텍스처·소리·글꼴 (깃에 올리지 않음, Audio/Sfx, Audio/Music, Fonts 포함)
└─ Audio/         직접 만든 소리 (VARCO로 만든 소리는 Art/Varco/Audio)
```

- VARCO 3D로 뽑았거나 외부에서 가져온 에셋은 `Art/Varco/` 아래에만 둔다. 이 폴더는 `.gitignore`에 들어 있어 커밋되지 않는다. 다른 PC에서 작업하려면 폴더를 `.meta` 파일까지 통째로 복사해야 프리팹 참조가 유지된다.
- 데이터 에셋 이름: `종류_번호_이름` (예: `Tree_01_WeepingWillow`, `Tree_03_GlowingTree`).
- 파일과 폴더를 옮길 때는 Unity 에디터 안에서 옮기거나, 탐색기/git으로 옮길 때 `.meta` 파일을 같이 옮긴다. `.meta`가 빠지면 참조가 끊긴다.

## 클래스 내부 순서

1. 상수
2. `[SerializeField]` 필드
3. private 필드
4. 프로퍼티, 이벤트(Observable)
5. Unity 메시지 (`Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` 순)
6. public 메서드
7. private 메서드

## Update 금지

`Update` / `FixedUpdate` / `LateUpdate`(VContainer `ITickable` 포함)를 쓰지 않는다.

| 하고 싶은 것 | 쓰는 것 |
|---|---|
| 입력 | Input System의 `performed` / `canceled` 이벤트 |
| 값 변화에 반응 | R3 구독 |
| 기다리기, 시간 재기 | UniTask (`UniTask.Delay`, `UniTask.WaitUntil`) |
| 부드럽게 바꾸기(이동·회전·페이드) | DOTween |
| 정말 매 프레임 해야 하는 일(물리 이동 등) | R3 `Observable.EveryUpdate()` / `Observable.EveryUpdate(UnityFrameProvider.FixedUpdate)`를 구독하고 `.AddTo`로 수명을 묶는다 |
| 협동 모드의 서버 주기 처리(분쇄 등) | Netcode `NetworkManager.NetworkTickSystem.Tick` 이벤트(예외). 스폰될 때 구독하고 디스폰될 때 반드시 뗀다. `Update`·`ITickable`은 여전히 쓰지 않는다 |

- 협동 모드의 네트워크 동작은 EditMode 테스트가 안 되므로, 계산은 순수 클래스(`Backpack`, `Grinder`, `LobbyRule` 등)로 빼서 테스트하고 네트워크 동작은 플레이 모드(Multiplayer Play Mode)에서 확인한다.
- 목재 조각 프리팹은 레이어 2(Ignore Raycast)에 둔다. 베기 판정(`DamageableQuery`)은 모든 레이어를 보지만 조각에는 `IDamageable`이 없어 건너뛴다. 레이어 2는 `PlayerBackpack`의 다시 줍기 검색과 조각 트리거의 excludeLayers에 쓴다.

## 의존과 생성

- 다른 스크립트는 구체 클래스가 아니라 인터페이스로 받는다. 받는 방법은 VContainer 생성자 주입(또는 `[Inject]`)이다. 싱글톤과 `FindObjectOfType`은 쓰지 않는다.
- 자주 생기고 사라지는 오브젝트는 `Instantiate`/`Destroy` 대신 오브젝트 풀을 쓴다.
- 게임 화면 글자는 영어로 쓰고 `LocalizationTable_01_Default`에 한국어를 함께 넣는다. 고정 글자는 `LocalizedText`를 붙이고, 코드가 쓰는 글자는 `ILocalizationService.Text`/`Format`을 거친다. 강화·스테이지 이름이나 설명을 바꾸면 번역표의 영어 원문도 같이 바꾼다.
- 강화 설명의 수치는 퍼센트로 쓴다. 더하기(Flat) 강화도 기본값 대비 %로 적는다(예: 공격력 기본 1에 +1 → "+100% damage", 가방 기본 100에 +50 → "Backpack +50%"). 기본값을 바꾸면 설명 %도 다시 계산한다.

## 주석

- public 메서드에는 필요하면 `///` 요약을 단다.
- 할 일은 `// TODO: 내용 (작성자)` 형식으로 쓴다.

## 테스트

- 로직은 Unity Test Framework의 EditMode 테스트로 확인한다. 파일은 `Scripts/Editor/Tests/`에 둔다(별도 asmdef 없이 Assembly-CSharp-Editor에서 NUnit을 쓴다).
- 실행: Unity 메뉴 Window → General → Test Runner → EditMode → Run All.
- 테스트를 먼저 쓰고 실패하는 것을 본 뒤 구현한다.
- SO는 `ScriptableObject.CreateInstance` 후 `SerializedObject`로 private 필드를 채운다(`UpgradeTestUtil`). 다른 시스템은 의존 없는 실제 클래스(`Wallet` 등)를 쓰고, 화면·씬 전환처럼 Unity가 필요한 것만 가짜(`FakeUpgradeTreeView`, `FakeSceneLoader`)로 바꾼다.

## 수치와 데이터

- 밸런스 수치(체력, 보상, 비용, 배율)는 코드에 직접 쓰지 않고 ScriptableObject에 둔다.
- ScriptableObject의 값은 런타임에 바꾸지 않는다. 바뀌는 값(현재 체력 등)은 컴포넌트가 따로 들고 있는다.

## UniTask

- 코루틴 대신 UniTask를 쓴다.
- 비동기 메서드는 `CancellationToken`을 마지막 매개변수로 받는다. MonoBehaviour에서는 `destroyCancellationToken`을 넘긴다.
  ```csharp
  private async UniTask PlayFallAsync(CancellationToken token)
  {
      await UniTask.Delay(TimeSpan.FromSeconds(1f), cancellationToken: token);
  }
  ```
- 결과를 기다리지 않는 호출은 `UniTaskVoid`와 `.Forget()`을 쓴다. `async void`는 쓰지 않는다.

## R3

- 값 변화를 알릴 때는 `ReactiveProperty`, 일회성 이벤트는 `Subject`를 쓴다.
- 밖에는 읽기 전용으로만 노출한다.
  ```csharp
  private readonly ReactiveProperty<int> _wood = new(0);
  public ReadOnlyReactiveProperty<int> Wood => _wood;

  private readonly Subject<ForestHit> _onTreeFelled = new();
  public Observable<ForestHit> OnTreeFelled => _onTreeFelled;
  ```
- 구독은 반드시 `.AddTo(this)`로 수명을 묶는다. 직접 만든 `ReactiveProperty`, `Subject`는 `OnDestroy`에서 `Dispose()` 한다.
- 시스템끼리 직접 참조하는 대신 Observable로 연결한다. (예: 나무가 쓰러지면 재화, UI, 패시브가 각각 구독해서 반응)
- 값이 있는 스트림에 `ThrottleFirstLastFrame`을 쓰지 않는다. R3 1.3.1은 값이 몰린 뒤 하나만 바뀌면 기본값(0)을 다시 내보낸다. 프레임마다 한 번만 받으려면 `ThrottleLastFrame(1)`을 쓴다(값을 안 보는 알림은 괜찮다).
