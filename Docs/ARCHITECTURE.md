# 구조

VContainer로 조립한다. 조립 담당은 두 단계다.

- **`RootLifetimeScope`** (앱 전체에 하나, 씬이 바뀌어도 유지): 재화·강화·기록·저장·씬 전환·협동 접속(`NetworkManager`, `RelayConnectionService`, `CoopSessionFlow`). 프리팹 `Prefabs/Core/RootLifetimeScope`를 `Settings/VContainerSettings`에 Root로 등록해 두어 게임이 켜질 때 자동으로 만들어진다.
- **씬별 LifetimeScope** (`TitleLifetimeScope`, `GameLifetimeScope`, `EndingLifetimeScope`, `CoopLifetimeScope`): 그 씬에서만 사는 것. Root를 자동으로 부모로 삼아 Root에 등록된 것을 그대로 받아 쓴다.

각 클래스는 생성자(또는 `[Inject]`)로 **인터페이스만** 받는다. 싱글톤과 `FindObjectOfType`은 쓰지 않는다.

> `VContainerSettings`의 `DisableScriptModifier`는 켜 둔다. 끄면 VContainer가 새로 만든 `*LifetimeScope.cs`를 빈 템플릿으로 덮어쓴다. 켜 둬도 에디터 밖에서 새 파일을 만들면 덮어쓸 때가 있으니, 만든 뒤 내용이 남아 있는지 확인하고 비었으면 다시 쓴다(`.meta`가 생긴 뒤에는 덮어쓰지 않는다).

## Root 계층 (씬 너머 유지)

| 클래스 | 인터페이스 | 맡는 일 |
|---|---|---|
| `Wallet` | `IWallet`, `ISaveable` | 재화: 목재(일반, 환생 때 0), 세계수의 씨앗(환생 재화, 유지). 번 목재를 `OnWoodEarned`로 알린다 |
| `PlayerRecords` | `IPlayerRecords`, `ISaveable` | 누적 기록(벤 나무, 세션 수) |
| `UpgradeService` | `IUpgradeService`, `ISaveable` | 강화 레벨, 다음 비용, 구매(`UpgradeData.Currency`가 목재면 목재, 씨앗이면 씨앗으로). `ResetRunUpgrades`는 목재 강화만 0으로 |
| `PrestigeService` | `IPrestigeService`, `ISaveable` | 환생: 이번 회차에 번 목재, 조건(`PrestigeRule`, 수치와 회차별 필요 스테이지 해금 `GetRequiredUnlock(횟수)`는 `PrestigeSettings`), 환생 처리(목재 0, 목재 강화 초기화, 씨앗 지급(회차마다 늘어남), 횟수 +1), 환생 횟수 공격력 배율 `DamageMultiplier` |
| `StatService` | `IStatService` | 강화 효과를 모아 최종 수치 계산. 공격력에는 환생 배율(`IPrestigeService.DamageMultiplier`)도 곱한다 |
| `SaveService` | `ISaveService` | 시작할 때 불러오기, 저장, 앱 종료 시 저장 |
| `LocalizationService` | `ILocalizationService`, `ISaveable` | 화면 언어(English / Korean). 영어 원문을 키로 `LocalizationTable`(`Data/Localization/`)에서 한국어를 찾는다(`Text`, `Format`, 단계 이름의 로마 숫자는 그대로 붙임). 처음엔 시스템 언어, 고른 언어는 세이브(`SaveData.Language`) |
| `SettingsService` | `ISettingsService`, `ISaveable` | 배경음·효과음 볼륨(0~1, `SaveData.MusicVolume`·`SfxVolume`). `AudioManager`가 `IAudioService`에 적용, `AutoSaveManager`가 바뀌면 0.5초 뒤 저장 |
| `AutoSaveManager` | — | 강화 구매 직후 저장 |
| `SceneLoader` | `ISceneLoader` | 저장 후 씬 전환 (`SceneId`: Title / Game / Ending / Coop) |

## 게임 흐름 (상태 머신)

`GameStateMachine`(`IGameStateMachine`)이 지금 단계 하나만 들고 있고, 단계는 `IGameState`(`Enter` / `Exit`)를 구현한 클래스다. 매 프레임 도는 일은 없고, 각 상태가 `Enter`에서 이벤트를 구독하고 `Exit`에서 끊는다.

```
GameInitializer → ForestState(벌목) → ResultState(결과) → UpgradeState(강화) → ForestState …
                                                            └ REROOT 확인 → PrestigeState(환생 스킬창) → UpgradeState
                                                            └ Ending 강화 구매 → EndingScene
```

- `ForestState`: 세션을 시작하고, 세션이 끝나면 `ResultState`로 넘긴다.
- `ResultState`: 결과 창을 띄우고, Continue를 누르면 `UpgradeState`로 넘긴다. 나갈 때 창을 닫는다.
- `UpgradeState`: 강화 스킬트리를 열고 노드 클릭을 구매로 처리한다. 왼쪽 아래 REROOT 버튼(진행 바)과 확인 창으로 환생하고 `PrestigeState`로 넘긴다. Start 버튼 옆 스테이지 선택기(◀ 이름 ▶)로 `IStageService`의 스테이지를 고른다. Start를 누르면 `ForestState`로 넘긴다. 엔딩 강화는 확인 창을 거쳐 사고 `ISceneLoader.LoadAsync(SceneId.Ending)`로 넘어간다. 이미 산 엔딩을 누르면 확인 없이 엔딩을 다시 본다.
- `PrestigeState`: 환생 스킬창(`IPrestigeView`, `PrestigeTreePanel`)을 열어 씨앗으로 영구 강화(씨앗 강화)를 사게 하고, Continue를 누르면 Head Start만큼 목재(`StatType.StartingWood`)를 준 뒤 `UpgradeState`로 돌아간다. 이 창은 환생 직후에만 열리므로 시작 목재도 환생마다 한 번이다.
- 단계에 딸린 화면(결과, 강화 등)은 그 상태가 직접 열고 닫는다. 늘 떠 있는 화면(HUD, 일시정지)은 `UIManager`가 맡는다. HUD는 세션 중(`ISessionService.IsActive`)에만 보이고, 결과·강화 화면에서는 숨는다(그 화면의 제목·재화와 겹치지 않게). 대미지 숫자도 `UIManager`가 잇는다: 플레이어(`IPlayerControl.OnDamageDealt`, 타격마다 `DamageHit` 위치·피해·치명타)를 받아 `IDamageNumberView`(`DamageNumberView`)에 넘긴다. 보통은 흰색, 치명타는 빨간색으로 크게 떠오르고, 글자는 풀로 재사용한다. 좁은 칸의 큰 수(목재 표시, 노드 비용, REROOT 진행)는 `ShortNumber.Format`으로 줄여 쓴다(100만 미만은 쉼표, 그 위는 1.25M / 1.5B, 소수 둘째 자리 아래는 버림). 툴팁의 비용은 정확한 값 그대로다.

## 강화와 수치

- **데이터:** `UpgradeData`(SO, `Data/Upgrades/`) 하나가 강화 하나. id, 최대 레벨, 비용(`baseCost × growth^level`), 효과 목록(`UpgradeEffect`: 어떤 `StatType`을 Flat/Percent로 레벨당 얼마, `StartLevel`부터. 예: Lightning의 튀기기는 2단계부터).
- **목록:** `UpgradeCatalog`(SO)에 모아 `RootLifetimeScope` 프리팹에 연결. `EndingUpgrade`에 사면 엔딩을 보는 강화를 지정한다(목록에도 들어 있어야 저장된다, 최대 레벨 1). 지금은 비워 두었다(엔딩은 세계수 스테이지 작업 때 다시 넣는다). 비어 있으면 엔딩 흐름은 쓰이지 않는다.
- **스킬트리:** `UpgradeData.Prerequisites`를 **모두** 1레벨 이상 사야 열린다(`IUpgradeService.IsUnlocked`). 안 열린 강화는 살 수 없다. 노드를 어떤 모습으로 보일지는 `UpgradeNodeStateResolver`(`UpgradeNodeState`: Hidden / Affordable / TooExpensive / Owned / Maxed / NeedsPrestige / NeedsPreviousStage)가 정한다. 이미 산 강화는 열림과 상관없이 보인다. `UpgradeData.RequiredPrestiges`가 있으면 환생 횟수가 모자랄 때 NeedsPrestige(노드에 "REROOT n")로 보이고, `UpgradeState`가 구매를 막는다(강화 서비스는 Root에서 환생 서비스보다 먼저라 환생 횟수를 모른다). 스테이지 해금 노드는 바로 앞 스테이지가 열려 있어야 산다(`StageUnlockOrder`, 스테이지 카탈로그 순서 기준). 아니면 NeedsPreviousStage(노드에 앞 스테이지 이름, 툴팁에 "시든 숲 먼저 열기")로 보이고 `UpgradeState`가 구매를 막는다. 해금 노드가 트리의 여러 갈래에 흩어져 있어도 스테이지는 순서대로 열리고, 연결선은 늘지 않는다.
- **노드 위치:** 데이터가 아니라 트리 프리팹 `Prefabs/UI/UpgradeTreePanel`에 `UpgradeNodeView`로 직접 배치한다. 지금은 가운데에서 6갈래가 뻗고 모든 노드가 부모 하나에만 이어지는 구조(강화 아이콘은 `UpgradeData.Icon`, 스프라이트는 `Art/UI/UI_Icon*`. 육각형 노드 `Art/UI/UI_Hex`, `UI_HexOutline`, 스테이지 해금은 1.3배)다. 메뉴 `REROOT/Validate Upgrade Tree`가 카탈로그와 노드가 맞는지, 선행 관계가 순환하지 않는지 검사한다.
- **계산:** `StatService.Evaluate(stat, baseValue)` = `(기본값 + Flat 합) × (1 + Percent 합)`, 공격력만 여기에 환생 배율(`1 + 환생 횟수 × DamageBonusPerPrestige`)을 곱한다. 레벨이나 환생 횟수가 바뀌면 `OnChanged`를 알린다.
- **쓰는 쪽:** 기본값은 각자의 SO(`PlayerStatsData`, `SessionSettings`, `TreeData`)에 두고, 쓸 때 `Evaluate`를 거친다. 예: `PlayerStats`(공격력·공속·범위·이동속도·치명타 확률·도끼 날리기/번개 확률), `SessionManager`(세션 시간), `RewardManager`(나무 획득량). 세션 시간은 `Endurance` 강화(`SessionDuration`)로만 늘어나고, 나무를 베어도 시간은 늘지 않는다. 치명타는 `PlayerAttack`이 맞은 나무마다 `CriticalHit`(순수 계산)으로 따로 굴리고, 배율은 `PlayerStatsData.CritMultiplier`(2배)를 쓴다.

## 세이브

- `persistentDataPath/save.json`, Newtonsoft JSON. 임시 파일에 쓴 뒤 교체해서 쓰다 꺼져도 깨지지 않는다. 읽을 수 없는 파일은 `.broken`으로 복사해 두고 새로 시작한다.
- `SaveData`에 `Version`이 있다. 구조를 바꾸면 `CURRENT_VERSION`을 올리고 `SaveService.Migrate`에 옛 버전 변환을 추가한다.
- 저장 대상은 `ISaveable`(`Load` / `Write`)을 구현하고 Root에 등록만 하면 `SaveService`가 모두 모아 처리한다.
- 저장 시점: 세션 종료(`SessionSaveTrigger`), 강화 구매·환생(`AutoSaveManager`, 환생도 강화 레벨이 바뀌므로 저장된다), 씬 전환(`SceneLoader`), 앱 종료(`SaveService`). 세이브 버전 2부터 씨앗·환생 횟수·이번 회차 목재를 저장한다.
- 없어진 강화 id는 무시하고, 최대 레벨을 넘는 값은 잘라낸다.

## 게임 씬 매니저 (역할 하나씩)

| 매니저 | 맡는 일 | 의존 |
|---|---|---|
| `GameInitializer` | 씬 시작 시 한 번: 맵 경계, 카메라 범위, 플레이어 생성, 첫 단계(`ForestState`) 진입 | `IMapBoundary`, `ICameraController`, `IPlayerSpawner`, `IGameStateMachine` |
| `SessionManager` (`ISessionService`) | 세션 시작과 끝, 결과 알림 | `IForest`, `ISessionTimer`, `IWallet`, `IPlayerSpawner`, `ICameraController`, `IStatService` |
| `PauseManager` (`IPauseService`) | 일시정지, ESC, `Time.timeScale` | `ISessionService` |
| `RewardManager` | 나무 보상(재화 지급) | `IForest`, `IWallet`, `ISessionService`, `IStatService` |
| `PlayerControlManager` | 플레이어 조작 켜고 끄기 (플레이어 있음 && 세션 중 && 안 멈춤) | `IPlayerSpawner`, `ISessionService`, `IPauseService` |
| `UIManager` | HUD·일시정지 창과 서비스 연결 (MVP의 프레젠터) | 뷰 인터페이스 + 서비스 |
| `AudioManager` | 게임에서 일어나는 일에 맞춰 어떤 소리를 낼지 결정 | `IAudioService`, `IPlayerSpawner`, `IForest`, `ISessionService`, `IPauseService`, `IUpgradeService`, 뷰 인터페이스 |
| `RecordManager` | 누적 기록 갱신 | `ISessionService`, `IForest`, `IPlayerRecords` |
| `SessionSaveTrigger` | 세션이 끝나면 저장 | `ISessionService`, `ISaveService` |

매니저끼리는 서로를 직접 호출하기보다 R3 이벤트(`OnStarted`, `OnEnded`, `IsActive`, `IsPaused`)를 구독해서 반응한다.

## 메인 화면 (TitleScene)

게임을 켜면 처음 뜨는 씬(Build Settings 맨 앞). 씬은 메뉴 `REROOT/Build Title Scene`이 만든다(다시 돌리면 새로 만든다). 코드는 `Scripts/Title/`, 화면은 `Scripts/UI/`.

| 클래스 | 맡는 일 | 의존 |
|---|---|---|
| `TitleLifetimeScope` | 메인 화면 씬 조립(메뉴 `REROOT/Build Title Scene`이 씬을 만든다) | — |
| `TitlePresenter` | `Play Together` → 접속 창 열기, `Settings` → 설정 창 열기와 볼륨·언어 반영, `Quit` → `IApplicationQuitter.Quit` | `ITitleView`, `ISettingsView`, `ISettingsService`, `ILocalizationService`, `IConnectView`, `IApplicationQuitter` |
| `ConnectPresenter` | 접속 창(`ConnectPanel`, `IConnectView`): Host·참가 코드 Join을 누르면 "Connecting...", 끊기면 이유를 띄운다. 협동 씬에서 끊겨 돌아왔으면 `ICoopSession.TakePendingMessage()`의 이유와 함께 창을 연다. `Back`은 접속을 멈추고 창을 닫는다 | `IConnectView`, `IConnectionService`, `ICoopSession` |
| `TitlePanel` (`ITitleView`) | 제목 REROOT와 버튼 세 개 | — |
| `SettingsPanel` (`ISettingsView`) | 음악·효과음 슬라이더, 언어 버튼(English / 한국어), 닫기. 값은 Root의 `SettingsService`·`LocalizationService`가 저장한다 | — |
| `ApplicationQuitter` (`IApplicationQuitter`) | 게임 끄기(에디터에서는 플레이 모드 끝내기) | — |

## 엔딩 씬

| 클래스 | 맡는 일 | 의존 |
|---|---|---|
| `EndingLifetimeScope` | 엔딩 씬 조립 | — |
| `EndingFlow` | `Back to Forest` → `ISceneLoader.LoadAsync(SceneId.Game)`(진행은 그대로), `Quit` → 게임 종료 | `IEndingView`, `ISceneLoader` |
| `EndingPanel` (`IEndingView`) | 임시 엔딩 화면("The End", 버튼 두 개). 연출은 나중에 | — |

## 협동 모드 (CoopScene)

1~4인 1인칭 협동 씬이다. 쿼터뷰 `GameScene`·`EndingScene`은 그대로 남아 있고, 협동 씬은 그 옆에 따로 있다. 메인 화면의 `Play Together` 접속 창에서 방을 열거나 참가 코드로 들어오면, 호스트가 NGO 씬 관리로 이 씬을 열고 참가자는 따라온다. 나가거나 끊기면 메인 화면으로 돌아간다. 협동 코드는 `Scripts/Coop/`, 수치는 `CoopSettings`(`Data/Coop/`), 프리팹은 `Prefabs/Coop/`.

**네트워크 구조** (Netcode for GameObjects 2.14, Unity Transport, Unity Relay 참가 코드)

| 항목 | 내용 |
|---|---|
| 권한 | 호스트 권한. 피해 판정, 가방, 분쇄, 팀 돈은 서버(호스트)만 바꾼다. 참가자는 요청(RPC)만 보낸다 |
| 접속·씬 이동 | `NetworkManager`는 Root 프리팹 `Prefabs/Core/NetworkManager`(씬 관리 켬, 플레이어 자동 생성 끔)로 씬을 넘어 산다. 메인 화면에서 접속하면 `CoopSessionFlow`가 호스트일 때 `ICoopSceneSwitcher`(`NetworkCoopSceneSwitcher`, NGO `SceneManager.LoadScene`)로 협동 씬을 연다. 참가자는 접속할 때 NGO가 호스트의 씬으로 맞춰 준다(중간 참가 포함). |
| 씬 NetworkObject | `NetworkForest`(숲 seed·체력표), `GrinderMachine`(분쇄기), `TeamMoneySync`(팀 돈), `TeamUpgradeSync`(팀 강화)는 씬에 미리 놓여 있다. NGO 씬 관리가 씬을 열 때 스폰하고 참가자 쪽 것과 맞춰 준다. 새로 놓아도 따로 등록하지 않는다 |
| 플레이어 생성 | `CoopPlayerSpawner`(서버)가 만든다. 호스트는 씬이 열릴 때, 참가자는 씬을 다 불러왔을 때(`SceneManager.OnSynchronizeComplete`). 자리는 `CoopPlayer`가 스폰 뒤에 `ICoopSpawnPoint`로 잡는다 |
| 동적 NetworkObject | `CoopPlayer` 프리팹, `WoodChunk` 프리팹. `NetworkManager` 프리팹 목록에 넣고 `CoopLifetimeScope._injectedPrefabs`에도 넣는다 |
| 프리팹 풀 | `CoopNetworkBootstrap`이 씬 컨테이너를 만드는 자리(빌드 콜백)에서 프리팹마다 `InjectingPrefabHandler`(`INetworkPrefabInstanceHandler`)를 걸고, 씬이 닫히면 뗀다(참가자는 씬을 불러오자마자 다른 사람의 플레이어를 받으므로 `Start`를 기다리지 않는다). 컨테이너로 만들어 `[Inject]`를 넣고, 디스폰되면 풀로 돌려 다시 쓴다. 풀에서 꺼낸 것은 자리를 옮긴 뒤에 켠다 |
| 서버 주기 처리 | `NetworkManager.NetworkTickSystem.Tick` 이벤트(`GrinderMachine`). `Update`·`ITickable`은 쓰지 않는다 |
| 숲 동기화 | 호스트가 seed를 `NetworkVariable`로 나눈다. 모두 `TreeSpawner.Spawn(StageData, seed)`로 같은 숲을 깔고 나무를 번호로 주고받는다. 서버가 타격(번호·피해)만 보내고, 중간 참가자는 깐 뒤 서버에 체력표를 받아 맞춘다 |
| 팀 지갑·팀 강화 | `CoopLifetimeScope`가 기존 `Wallet`·`UpgradeService`·`StatService`를 협동 씬 전용 인스턴스로 한 번 더 등록한다(카탈로그는 `UpgradeCatalog_02_Coop`). 그래서 이 씬의 `IWallet`·`IUpgradeService`·`IStatService`·`UpgradeCatalog`는 Root(쿼터뷰 세이브) 것이 아니다. `ISaveable`로 등록하지 않으므로 세이브되지 않고, 호스트를 새로 열면 0에서 시작한다(협동 세이브는 다음 계획). `IPrestigeService`만 Root 것을 쓴다(공격력 배율) |
| 팀 돈 | 서버가 팀 지갑(`IWallet.Wood`)을 `NetworkVariable`에 써서 모두 같은 값을 본다(`TeamMoneySync`) |
| 팀 강화 | 누가 사든 팀 지갑에서 빠지고 모두에게 적용된다. 참가자는 Tab 강화창에서 구매 요청(카탈로그 번호)만 보내고, 호스트가 `IUpgradeService.TryPurchase`로 산 뒤 요청한 사람에게 결과를 보낸다. 레벨은 카탈로그 순서의 `NetworkList<int>`로 나누고(`TeamUpgradeLevels`), 참가자는 받은 레벨을 자기 협동 `UpgradeService`에 `Load`로 맞춰 화면에 그린다 |
| 강화 값 | 공격 속도·이동 속도는 서버가 자기 `IStatService`로 계산해 `CoopPlayer`의 서버 쓰기 `NetworkVariable<float>`에 쓰고(스폰 때와 강화가 바뀔 때), 주인은 그 값으로 휘두르고 걷는다. 서버는 `HitRateLimiter`로 `1/공격속도 × CoopSettings.HitRateTolerance`보다 빨리 온 타격을 버린다. 가방 용량(`BackpackCapacity`), 분쇄 속도(`GrindSpeed`), 목재당 돈(`MoneyPerWood`)도 서버가 `IStatService.Evaluate(스탯, CoopSettings 기본값)`으로 읽는다 |
| 필요한 Varco 에셋 | `Art/Varco/`는 깃에 없다. 새로 받은 저장소에서는 분쇄기 모델(`Art/Varco/Machines/Machine_01_LogGrinder.fbx`)이 Missing Prefab으로 보이지만 갈기와 충돌은 그대로 동작한다. 에셋은 따로 받아 넣는다 |
| 접속 | `IConnectionService`(`RelayConnectionService`)가 호스트 열기·참가·나가기를 맡는다. 호스트가 방을 열면 Unity Relay가 6자 참가 코드를 주고, 친구는 메인 화면 접속 창에 그 코드를 적어 인터넷 너머에서 참가한다(`com.unity.services.multiplayer`, Unity Gaming Services 익명 로그인). 코드는 `JoinCode`가 다듬고 검사하며, 접속 중에는 HUD 왼쪽 위에 보인다. 인원 제한은 `LobbyRule`, 끊긴 이유 문구는 `CoopDisconnectReason`("Host left", "Could not connect", "Server is full", "Wrong code", "Online service unavailable") |
| Unity Cloud 연결 | Relay를 쓰려면 Unity 프로젝트가 Unity Cloud 프로젝트에 연결되어 있고(Edit > Project Settings > Services) 대시보드에서 Relay가 켜져 있어야 한다. 연결이 없거나 인터넷이 없으면 "Online service unavailable"이 뜬다. Multiplayer Play Mode 가상 플레이어도 실행마다 다른 익명 프로필로 로그인한다 |
| 세션 끝 | 협동 씬에서 끊기면(나가기, 호스트 종료) `CoopSessionFlow`가 이유를 맡겨 두고 메인 화면으로 돌아가고, 접속 창이 그 이유를 띄운다(내가 나간 것은 이유 없이 닫힌 채). 메인 화면에서의 접속 실패는 접속 창이 바로 띄운다. 다시 호스트를 열거나 참가하면 숲을 새 seed로 새로 깐다. 접속 없이 협동 씬이 열리면 `CoopSceneGuard`가 메인 화면으로 보낸다 |

**클래스** (`Scripts/Coop/`, 화면은 `Scripts/UI/`)

| 클래스 | 인터페이스 | 맡는 일 |
|---|---|---|
| `CoopLifetimeScope` | — | 협동 씬 조립(`NetworkManager`·접속 서비스·`CoopSettings`는 Root) |
| `CoopSessionFlow` | `ICoopSession` | Root. 호스트가 접속되면 협동 씬 열기, 협동 씬에서 끊기면 이유를 맡기고 메인 화면으로(`TakePendingMessage`) |
| `NetworkCoopSceneSwitcher` | `ICoopSceneSwitcher` | Root. NGO 씬 관리로 협동 씬 열기, 지금 협동 씬인지 |
| `CoopPlayerSpawner` | — | 서버에서 플레이어 만들기(호스트는 시작할 때, 참가자는 동기화가 끝날 때) |
| `CoopSceneGuard` | — | 접속 없이 열린 협동 씬을 메인 화면으로 보낸다 |
| `RelayConnectionService` | `IConnectionService` | Root. 익명 로그인, Relay 자리 받기·코드로 참가, 호스트 열기·참가·`Shutdown`, 승인 콜백(`LobbyRule`, 플레이어는 만들지 않음), 접속·끊김 알림(`OnConnected`, `OnDisconnected`), 지금 방 코드(`JoinCode`), 호스트인지(`IsHost`). 내가 나가면 빈 이유로 알린다 |
| `CoopNetworkBootstrap` | — | 씬이 열릴 때 프리팹 핸들러 걸기, 닫힐 때 떼기 |
| `InjectingPrefabHandler` | `INetworkPrefabInstanceHandler` | 네트워크 프리팹 컨테이너 생성 + 풀 |
| `LeavePresenter` | — | 나가기 버튼(`LeavePanel`, `ILeaveView`). 내 플레이어가 있고 커서가 풀렸을 때(ESC 뒤)만 보이고, 누르면 `Shutdown`(메인 화면으로). 호스트가 나가면 참가자는 메인 화면에서 "Host left" |
| `CoopCursorLock` | `ICoopCursor` | ESC로 커서를 풀고, 화면(버튼 밖)을 클릭하면 다시 잠근다. 내 플레이어가 없으면 늘 풀려 있다. 창이 직접 잠그고 풀 수도 있다(`Lock`, `Unlock`) |
| `CoopUpgradePresenter` | — | Tab 강화창(`CoopUpgradePanel`, `ICoopUpgradeView`). 어디서든 Tab으로 열고 닫는다(게임은 멈추지 않음). 열면 커서를 풀고, Tab·닫기 버튼으로 닫으면 다시 잠그고, ESC로 닫으면 풀린 채로 둔다. 노드를 누르면 `ITeamUpgrades.RequestPurchase` |
| `CoopHudPresenter` | — | HUD(`CoopHud`, `ICoopHudView`): 팀 돈, 내 가방, 갈기 안내, 방 참가 코드. 내 플레이어가 없으면 숨긴다 |
| `LobbyCamera` | — | 내 플레이어가 생기기 전 화면을 비추는 카메라. 내 플레이어가 생기면 꺼진다 |
| `LocalPlayerRegistry` | `ILocalPlayer` | 내 플레이어(`CoopPlayer`) 기록 |
| `CoopPlayer` | — | 플레이어 프리팹 루트. 내 것일 때만 입력·카메라·AudioListener를 켠다. 스폰 때마다 다시 정한다. 서버가 계산한 공격·이동 속도를 `NetworkVariable`로 들고 있다 |
| `FirstPersonLook`, `FirstPersonMovement`, `FirstPersonAttack` | — | 시점, 이동, 베기(서버에 타격을 보내고 서버가 판정). 계산은 `LookAngles`, `LookDeltaFilter`(한 프레임에 누적되어 오는 마우스 값에서 늘어난 만큼만), `FirstPersonMove`, `HitRateLimiter`(서버 타격 간격 검사)(모두 순수) |
| `CoopSpawnPoint` | `ICoopSpawnPoint` | 플레이어가 서는 자리(`SpawnOffset`) |
| `NetworkForest` | — | 숲 seed·타격·체력표 동기화, 쓰러짐을 서버에서 한 번만 알림(`FelledGuard`). 체력표는 참가자 한 명에게 세션당 한 번만 보낸다 |
| `TreeFellEffectPlayer` | — | 나무가 무너질 때 파티클(모든 화면). 풀 크기는 `TreeFellEffect`에서 읽는다 |
| `WoodChunkSpawner` | `IWoodChunkSpawner`, `IStartable` | 서버 전용. 나무가 쓰러지면 밑동에서 목재 조각을 튀어나오게 한다. 바닥 한도(`FloorWoodLedger`)를 넘으면 오래된 조각부터 치운다. 보상량은 `IStatService`와 `PlayerCountScaling` |
| `WoodChunk` | — | 바닥 목재 하나. 서버가 물리를 계산하고 줍기를 판정한다. 양은 스폰 도중(`OnNetworkSpawn`)에 `IWoodChunkSpawner.ServerTakePendingAmount`로 정해 스폰 메시지에 실린다. 레이어 2(Ignore Raycast): 베기 판정은 `IDamageable`이 없어 건너뛰고, 레이어는 다시 줍기 검색과 줍기 트리거의 excludeLayers에 쓴다 |
| `PlayerBackpack` | — | 개인 가방(기본 용량 40 + 팀 강화 `BackpackCapacity`, `Backpack` 순수 계산). 서버만 담고 꺼낸다. 용량이 늘면 발밑 조각을 다시 줍는다. 디스폰되면 들고 있던 목재를 그 자리에 떨군다 |
| `GrinderMachine` | `IGrindZone` | 분쇄기. 범위 안에서 E를 누른 사람의 목재를 서버 틱마다 갈아(`Grinder`) 팀 돈에 더한다. 속도·목재당 돈은 팀 강화(`GrindSpeed`, `MoneyPerWood`). 연출은 `GrinderEffectView` |
| `TeamMoneySync` | `ITeamMoney` | 팀 돈 동기화 |
| `TeamUpgradeSync` | `ITeamUpgrades` | 팀 강화 동기화. 호스트를 열면 팀 지갑·강화를 비우고, 레벨 목록을 나누고, 구매 요청을 받아 결과를 요청한 사람에게 보낸다(`UpgradePurchaseResult`) |

- 새 협동 클래스도 매니저·세이브·풀을 새로 만들지 않고 위 클래스에 붙인다. 네트워크가 필요 없는 계산은 순수 클래스로 빼서 EditMode 테스트를 쓴다.
- 협동 모드 세이브는 아직 없다(다음 계획: 호스트 세이브).
- 협동 강화 추가: 새 `UpgradeData`(`Data/Upgrades/Coop/`)를 `UpgradeCatalog_02_Coop`에 넣고, 같은 종류의 다음 단계는 앞 단계를 선행으로 건다. `REROOT/Coop/Build Upgrade Panel`이 `Prefabs/UI/CoopUpgradePanel`을 다시 만든다(갈래마다 밑에서 위로 한 칸씩, `UpgradeTreeLayout`). 그 뒤 `REROOT/Validate Upgrade Tree`. 환생(씨앗) 강화창은 따로 만든다(다음 계획).

## 씬 오브젝트 (MonoBehaviour)

- `TreeSpawner` (`IForest`): 숲 깔기·치우기. `Spawn(StageData)`로 스테이지의 나무 2종을 섞어 깐다. 협동 숲은 같은 숲을 맞추려고 `Spawn(StageData, int seed)`를 쓰고, 번호로 주고받게 `SpawnedCount`, `IndexOf`, `GetAt`, `SetHealthWithoutEffects`(연출·이벤트 없이 체력만 맞춤)를 준다. `_treeScale`은 나무 크기 배율이고, `_fellEffect`(`TreeFellEffect` SO)를 넣으면 나무가 눕지 않고 제자리에서 무너진다(`Trees.SetFellEffect` → `TreeView.PlayCrumbleAsync`, 곡선은 `CrumbleCurve`). `GameScene`은 `_fellEffect`를 비워 두어 예전 쓰러짐 그대로다. 자리 계산은 `ForestLayout`, 자리마다 어느 나무를 놓을지는 `StageTreePicker`(가운데는 첫 번째 나무, 바깥 테두리 구역은 두 번째 나무. 둘 다 순수 계산), 재사용은 `TreePool`. `TreePool.Get(TreeData)`는 데이터의 프리팹(모델) 풀에서 꺼낸 뒤 `Trees.ResetState(TreeData)`로 체력·보상을 그 데이터로 맞춘다. 그래서 같은 모델을 스테이지마다 다른 체력으로 쓸 수 있다.
- `StageData` (`Data/Stages/Stage_##_*`): 스테이지 하나의 나무 2종(`PrimaryTree`, `SecondaryTree`), 바깥 구역 넓이 비율(`SecondaryRatio`), 경계 굴곡(`BorderWobble`). `UnlockUpgrade`(사면 열리는 강화, 비우면 처음부터 열림)도 가진다. 순서는 `StageCatalog_01_Default`.
- `StageService` (`IStageService`, 씬): 열린 스테이지 중 다음 세션에 들어갈 스테이지(`Selected`)를 고른다. 해금은 따로 저장하지 않고 해금 강화의 레벨로 정하므로, 강화가 초기화되면(환생) 스테이지도 닫힌다. 새 스테이지가 열리면 그 스테이지를 고르고, 고른 스테이지가 닫히면 열린 마지막 스테이지로 돌아간다. `SessionManager`가 세션을 시작할 때 `Selected`로 숲을 깐다. 스테이지 목록 창을 위해 모든 스테이지(`Stages`)와 해금 여부(`IsUnlocked`), 열린 스테이지로 바로 옮기기(`Select`)도 준다.
- `Trees` (`IDamageable`): 나무 로직(체력, 판정, 쓰러짐 알림). 겉모습 연출은 `TreeView`. 일반 나무는 모두 `StandardTree`(`Trees`를 상속, 추가 동작 없음)이고 나무마다 다른 것은 모델과 `TreeData`뿐이다. 체력·보상은 프리팹에 붙은 값이 아니라 꺼낼 때 받은 `TreeData`를 쓴다(`Data`).`SetHealthWithoutEffects`로 연출 없이 체력만 맞출 수 있고(협동 중간 참가), 연출은 `_fellEffect`가 있을 때 `PlayCrumbleAsync`, 없으면 `PlayFallAsync`다.
- `PlayerSpawner` (`IPlayerSpawner`): 컨테이너로 플레이어를 만들어 `PlayerStats`를 주입한다.
- `PlayerController` (`IPlayerControl`): 바깥이 플레이어를 다루는 유일한 창구. `PlayerMovement`, `PlayerAttack`, `PlayerAnimator`는 내부 구현.
  - 바라보는 방향은 `PlayerFacing`(순수 클래스)이 정한다. 공격 버튼을 누르고 있는 동안 `PlayerAttack`이 방향을 고정하고, 이동은 위치만 바꾼다. 판정도 고정된 방향으로 한다.
  - 마우스 조준: 공격 버튼을 누르고 있는 동안 매 프레임 마우스가 가리키는 바닥 지점(캐릭터 높이의 수평면) 쪽으로 돈다(`MouseAim`, `ICameraController.ScreenPointToRay`). 판정은 맞는 순간의 방향으로 한다. 이동(WASD)은 바라보는 방향을 바꾸지 않는다.
  - 타격 공통: 범위 안 대상 찾기는 `DamageableQuery`, 대상 하나 때리기(치명타 굴림·피해·`DamageHit`)는 `PlayerHit.Deal`(`DamageHit.IsFelled` = 이 타격으로 쓰러졌는지). 대미지를 내는 컴포넌트는 `IDamageSource`를 구현하고, `PlayerController`가 플레이어에 붙은 것을 모두 합쳐 `OnDamageDealt`로 내보낸다.
  - 일반 강화 효과: 치명타 배율은 `PlayerStats.CritMultiplier`(Brutal Edge, `StatType.CritMultiplier`). Double Strike는 `PlayerAttack`이 맞은 나무마다 `DoubleStrikeChance`로 한 번 더 때린다. Splinter는 `SplinterSkill`이 `PlayerAttack.OnDamageDealt` 중 쓰러뜨린 타격을 받아, 피해 × `SplinterDamage`(`Splinter.Damage`)를 `PlayerStatsData.SplinterRadius` 안 나무에 준다(Splinter 피해로는 다시 터지지 않음). Lucky Harvest는 `RewardManager`가 `DoubleWoodChance`로 목재를 두 배(`LuckyDrop.Apply`)로 준다. 막판 몰아치기(`Finale`, 마지막 `SessionSettings.FinaleSeconds`초): `PlayerStats`가 `ISessionTimer.Remaining`을 보고 공격력에 `FinaleDamage`(Second Wind)를 곱하고, `RewardManager`가 목재에 `FinaleWood`(Final Harvest)를 곱한다. 영구 강화가 필요한 목재 강화(Storm Caller, Boomerang)는 선행 강화에 그 씨앗 강화를 함께 넣는다(다른 창이라 선은 그리지 않는다).
  - 패시브 스킬(환생 영구 강화): `PlayerAttack.OnSwingHit`(`SwingHit`: 위치·방향·타격 지점)을 받아 확률로 발동한다. `AxeThrowSkill`은 도끼 모델을 풀에서 꺼내 DOTween으로 날리고(경로는 `ThrownAxePath`), `LightningSkill`은 가까운 대상(`LightningTargets.Pick`)에 풀링한 `LineRenderer` 번개와 점광원 섬광을 띄우고, `LightningChains`가 있으면 맞은 나무마다 옆 나무(`LightningTargets.PickChain`)로 번개를 튀긴다. 확률은 `PlayerStats.AxeThrowChance`/`LightningChance`, 나머지 수치는 `PlayerStatsData`.
- `GameCamera` (`ICameraController`), `MapBoundary` (`IMapBoundary`). `GameCamera`는 화면을 그리는 `Main Camera`를 참조해 마우스 위치를 광선으로 바꾼다.
  - 마우스 휠 줌: `GameCamera`가 Cinemachine `PositionComposer`의 거리를 바꾼다. 씬에 정해 둔 처음 거리(17)가 가장 가까운 거리, `_maxDistance`(28)가 가장 먼 거리. 계산은 `CameraZoom`(순수 계산). 휠은 `PlayerControlManager`가 조작을 켤 때만 받는다(강화 화면의 휠 줌과 겹치지 않게).
  - 카메라는 정면 쿼터뷰다(`GameCamera` 오브젝트 회전 (45, 0, 0), Cinemachine `PositionComposer` 거리 17). 각도는 이 Transform 한 곳에만 있다. 좌우 회전을 다시 넣어도 이동이 따라온다.
  - `PlanarRotation`(카메라의 좌우 회전만)을 `PlayerMovement`가 주입받아 WASD를 화면 방향으로 바꾼다(`MoveBasis.ToWorld`, W = 화면 위쪽). 플레이어는 처음에 화면 아래쪽을 본다.
- `AudioPlayer` (`IAudioService`): 배경음 1채널과 효과음 여러 채널. 소리 파일과 볼륨은 `SoundLibrary`.
- 언어: 고정 글자(버튼·제목)는 `LocalizedText`(영어 원문을 들고 있음)를 붙이고, 그 화면 뷰가 `[Inject] Construct(ILocalizationService)`에서 `LocalizedText.BindAll(this, ...)`로 묶는다. 코드가 쓰는 글자(비용, 강화 이름·설명, 스테이지 이름, 결과 제목)는 뷰가 `ILocalizationService.Text`/`Format`으로 직접 바꾼다. 한글은 `Art/Varco/Fonts/NotoSansKR/`의 Noto Sans KR(OFL, 동적 TMP 글꼴)을 Cinzel·Nunito의 대체 글꼴로 걸어 나온다(외부 글꼴이라 깃 제외, 따로 공유).
- 일시정지(설정) 창 `PausePanel`: ESC로 열려 계속하기·강화하러 가기와 배경음·효과음 슬라이더, English / 한국어 버튼이 있다. `UIManager`가 `ISettingsService`·`ILocalizationService`와 잇는다.
- 뷰: `SessionHud` (`IHudView`), `PausePanel` (`IPauseView`), `SessionEndPanel` (`ISessionEndView`), `UpgradeTreePanel` (`IUpgradeTreeView`, 노드는 `UpgradeNodeView`, 스테이지 목록 창의 줄은 `StageListRow`가 `StageListItem`을 그린다) — 시스템을 모르고 표시와 클릭 알림만 한다. 강화 트리의 스크롤 영역은 위(130)·아래(150) 바 사이라 노드가 바에 가리지 않는다.
- UI 스타일: 어두운 카드 + 상태별 색 테두리 + 금색 강조. 스프라이트는 `Art/UI/`(`UI_RoundRect`, `UI_RoundOutline`, `UI_Vignette`, `UI_Pip`, `UI_IconWood`, `UI_IconClock` 등, 직접 그린 것이라 깃에 올린다), 글꼴은 제목 Cinzel·본문 Nunito(Google Fonts, OFL)로 `Art/Varco/Fonts/`에 둔다(외부 에셋이라 깃 제외, 따로 공유). 강화 노드는 `UpgradeNodeView`가 테두리 색·레벨 점·목재 비용을 그리고, 선행 강화를 산 연결선은 금색으로 칠한다.

## 새 기능을 붙이는 법

- **새 강화:** `Data/Upgrades/`에 `UpgradeData`를 만들고(선행 강화 지정) `UpgradeCatalog_01_Default`에 추가한 뒤, `UpgradeTreePanel` 프리팹에 `UpgradeNode`를 하나 놓고 데이터를 연결한다. `REROOT/Validate Upgrade Tree`로 확인한다. 코드는 안 바꾼다. 협동 강화는 `UpgradeCatalog_02_Coop`에 넣고 `REROOT/Coop/Build Upgrade Panel`로 `CoopUpgradePanel`을 다시 만든다(협동 모드 절).
- **강화가 바꿀 새 수치:** `StatType`에 값을 추가하고, 그 수치를 쓰는 곳에서 `IStatService.Evaluate`를 거치게 한다.
- **새 게임 단계(강화 화면, 로딩 등):** `IGameState`를 구현한 클래스를 만들고 `GameLifetimeScope`에 `Register<T>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf()` 한 줄 추가한다. 넘어가는 쪽에서 `owner.ChangeState<T>()`를 부른다.
- **저장할 새 값:** `SaveData`에 속성을 추가하고, 그 값을 가진 클래스가 `ISaveable`을 구현해 Root에 등록한다. 기존 세이브와 안 맞으면 버전을 올리고 `Migrate`에 변환을 넣는다.
- **새 씬:** `SceneId`에 값을 추가하고 `SceneLoader`의 이름 표에 씬 이름을 넣은 뒤 Build Settings에 씬을 등록한다(지금: `TitleScene`(맨 앞), `GameScene`, `EndingScene`, `CoopScene`. `ProjectSettings` 변경이라 따로 커밋). 씬마다 자기 LifetimeScope를 하나 두면 Root가 자동으로 부모가 된다.
- **새 공격 대상(바위 등):** `IDamageable`만 구현하면 `PlayerAttack`이 그대로 때린다.
- **새 나무 종류:** 기존 나무 프리팹(`Prefabs/Trees/Tree_##_*`)을 복제해 `Visual` 아래 모델만 바꾸고, 그 나무가 들어갈 `TreeData`의 `Prefab`을 새 프리팹으로 바꾼다. 모델은 Blender에서 높이 1, 바닥 중앙 피벗, 7,000 삼각형, 1024 텍스처로 맞추고, 스케일을 메시에 굽게(`FBX_SCALE_ALL`) FBX로 내보낸다(아니면 유니티에서 100배 작게 들어온다). 체력·보상은 `TreeData`에만 있다. 특별한 반응이 없으면 `StandardTree`를 그대로 쓴다. 특별한 반응이 필요할 때만 `Trees`를 상속해 `OnDamaged`/`FallAsync`를 재정의한다.
- **새 스테이지:** `Data/Stages/`에 `StageData`를 만들고 나무 2종과 비율을 넣은 뒤 `StageCatalog_01_Default`에 순서대로 추가한다. 해금하려면 해금용 `UpgradeData`(최대 1레벨, 효과 없음)를 만들어 `UnlockUpgrade`에 넣고, 강화 카탈로그와 `UpgradeTreePanel`에도 노드로 추가한다. 코드는 안 바꾼다.
- **사운드:** `SoundId` 맨 뒤에 값을 추가하고(중간에 넣으면 `SoundLibrary`에 저장된 번호가 밀린다) `SoundLibrary` 에셋(`Data/Audio/`)에 파일을 연결한 뒤, `AudioManager`에서 해당 이벤트를 구독해 `PlaySfx`를 부른다.
- **늘 떠 있는 새 화면:** 뷰 인터페이스를 만들고 `UIManager`에서 연결한다. 단계에 딸린 화면은 그 상태 클래스에서 연다.

## 등록 규칙

- 씬을 넘어 유지할 것: `RootLifetimeScope`. 그 씬에서만 쓸 것: 씬의 LifetimeScope.
- 씬 오브젝트·뷰: `RegisterComponent(...).AsImplementedInterfaces()`
- 시작 시 할 일이 있는 클래스: `RegisterEntryPoint<T>()` (`IInitializable`, `IStartable`). `ITickable`은 쓰지 않는다(코드 규칙의 Update 금지).
- 게임 단계: `Register<T>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf()`
- 그 밖의 서비스: `Register<T>(Lifetime.Singleton).AsImplementedInterfaces()`
