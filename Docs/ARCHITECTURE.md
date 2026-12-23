# 구조

VContainer로 조립한다. 조립 담당은 두 단계다.

- **`RootLifetimeScope`** (앱 전체에 하나, 씬이 바뀌어도 유지): 설정·언어와 저장, 씬 전환, 협동 접속(`NetworkManager`, `RelayConnectionService`, `CoopSessionFlow`), 접속 중 로딩 화면(`LoadingGate`, `LoadingScreenPresenter`). 프리팹 `Prefabs/Core/RootLifetimeScope`를 `Settings/VContainerSettings`에 Root로 등록해 두어 게임이 켜질 때 자동으로 만들어진다.
- **씬별 LifetimeScope** (`TitleLifetimeScope`, `CoopLifetimeScope`): 그 씬에서만 사는 것. Root를 자동으로 부모로 삼아 Root에 등록된 것을 그대로 받아 쓴다.

씬은 둘이다. `TitleScene`(메인 화면, Build Settings 맨 앞)과 `CoopScene`(1~4인 1인칭 협동, 게임 본편).

각 클래스는 생성자(또는 `[Inject]`)로 **인터페이스만** 받는다. 싱글톤과 `FindObjectOfType`은 쓰지 않는다.

> `VContainerSettings`의 `DisableScriptModifier`는 켜 둔다. 끄면 VContainer가 새로 만든 `*LifetimeScope.cs`를 빈 템플릿으로 덮어쓴다. 켜 둬도 에디터 밖에서 새 파일을 만들면 덮어쓸 때가 있으니, 만든 뒤 내용이 남아 있는지 확인하고 비었으면 다시 쓴다(`.meta`가 생긴 뒤에는 덮어쓰지 않는다).

## Root 계층 (씬 너머 유지)

| 클래스 | 인터페이스 | 맡는 일 |
|---|---|---|
| `LocalizationService` | `ILocalizationService`, `ISaveable` | 화면 언어(English / Korean). 영어 원문을 키로 `LocalizationTable`(`Data/Localization/`)에서 한국어를 찾는다(`Text`, `Format`, 단계 이름의 로마 숫자는 그대로 붙임). 처음엔 시스템 언어, 고른 언어는 세이브(`SaveData.Language`) |
| `SettingsService` | `ISettingsService`, `ISaveable` | 배경음·효과음 볼륨(0~1), 프레임 제한(`SaveData.FrameLimit`: 60·120·0 = 모니터 주사율까지, 처음 60), 그래픽 품질(`SaveData.GraphicsQuality`, 안 골랐으면 그래픽 메모리를 보고 정함) |
| `SaveService` | `ISaveService` | 시작할 때 불러오기, 저장, 앱 종료 시 저장 |
| `LearnedControls` | `ILearnedControls`, `ISaveable` | 이 컴퓨터의 플레이어가 익힌 조작(`SaveData.HasMoved`·`HasSwung`). 퀘스트 칸이 움직이기·베기 키를 처음 한 번만 알려 주는 데 쓴다. New Game이 비운다(`ConnectPresenter`) |
| `LaunchNotice` | `ILaunchNotice` | 켤 때 번쩍임 경고를 봤는지. 저장하지 않으므로 게임을 다시 켜면 또 보이고, 메인 화면으로 돌아왔을 때는 안 보인다 |
| `FrameRateLimiter` | (진입점) | 프레임 제한. 창이 앞에 있으면 설정에서 고른 제한(주사율이 배수면 수직 동기화로), 뒤로 가면 30fps(규칙은 순수 `FrameRatePolicy`). 에디터에서는 하지 않는다(Inspector만 눌러도 30fps로 떨어져서). 품질 설정의 VSync가 꺼져 있어도 코드가 켠다 |
| `JitWarmup` | (진입점) | 켤 때 낮은 우선순위 스레드로 게임 코드를 미리 컴파일한다(Mono 빌드는 처음 부르는 순간 컴파일해 첫 휘두르기가 끊긴다). 에디터에서는 하지 않는다 |
| `GraphicsQualityApplier` | (진입점) | 그래픽 품질(낮음·중간·높음)을 실행 중 렌더 파이프라인에 넣는다: 해상도 비율, 그림자 거리·단계, MSAA(값은 순수 `GraphicsQualityPolicy`, 높음 = 에셋 값 그대로). 에디터에서는 하지 않는다(에셋 파일이 바뀐다) |
| `CoopWorldStore` | `ICoopWorldStore`, `ISaveable` | 호스트 세이브 값(`SaveData.CoopWorld`, `CoopWorldData`). 협동 씬의 `CoopWorldSaver`가 지금 값을 주는 함수를 걸어 두면 저장할 때 그 값을 쓴다. 끊긴 뒤에는 마지막 값을 그대로 둔다 |
| `AutoSaveManager` | — | 언어·볼륨을 바꾸면 0.5초 뒤 저장 |
| `SceneLoader` | `ISceneLoader` | 저장 후 씬 전환 (`SceneId`: Title / Coop) |
| `RelayConnectionService`, `NetworkCoopSceneSwitcher`, `CoopSessionFlow` | `IConnectionService`, `ICoopSceneSwitcher`, `ICoopSession` | 협동 접속과 협동 씬 이동(협동 모드 절) |
| `LoadingGate` | `ILoadingGate`, `ILoadingReporter` | 로딩 화면을 보일지(순수). 접속되면 `Begin`, 끊기면 `Cancel`, 협동 씬이 내 플레이어·숲 준비를 둘 다 알리면 닫힘. 열지 않았을 때 온 알림(숲을 다시 받을 때)은 무시 |
| `LoadingScreenPresenter` | — | 접속 중 로딩 화면(`LoadingScreenView`, `ILoadingScreenView`, 프리팹 `Prefabs/UI/LoadingScreen`, 메뉴 `REROOT/Build Loading Screen`, 씬이 바뀌어도 남음): "Loading..."만 띄운다. 접속 이벤트를 `LoadingGate`에 전하고 그 값대로 켜고 끈다 |

## 강화와 수치

- **데이터:** `UpgradeData`(SO, `Data/Upgrades/Coop/`) 하나가 강화 하나. id, 최대 레벨, 비용(`baseCost × growth^level`, `firstLevelCost`가 있으면 1단계만 그 가격), 효과 목록(`UpgradeEffect`: 어떤 `StatType`을 Flat/Percent로 레벨당 얼마, `StartLevel`부터).
- **목록:** `UpgradeCatalog_02_Coop`(SO)를 `CoopLifetimeScope`에 연결한다.
- **화폐:** `UpgradeData.Currency`. `Wood`(팀 골드, Tab 강화창 `CoopUpgradePanel`의 탭들, `Data/Upgrades/Coop/CoopUpgrade_NN_*`)와 `Seed`(씨앗, 같은 창의 마지막 씨앗 탭, `Data/Upgrades/Coop/Seed/SeedUpgrade_NN_*`). 씨앗은 유물 나무를 베면 받는다. 씨앗 강화의 `RequiredRelics`는 찾은 유물 수 조건이다(`UpgradeNodeState.NeedsRelics`, 카드에 "Needs N relics").
- **선행:** `UpgradeData.Prerequisites`를 **모두** 1레벨 이상 사야 열린다(`IUpgradeService.IsUnlocked`). 안 열린 강화는 살 수 없다. 노드를 어떤 모습으로 보일지는 `UpgradeNodeStateResolver`(`UpgradeNodeState`)가 정한다.
- **계산:** `StatService.Evaluate(stat, baseValue)` = `(기본값 + Flat 합) × (1 + Percent 합)`. 레벨이 바뀌면 `OnChanged`를 알린다.
- **쓰는 쪽:** 기본값은 각자의 SO(`PlayerStatsData`, `CoopSettings`, `TreeData`)에 두고, 쓸 때 `Evaluate`를 거친다. 예: `CoopPlayer`(공격·이동 속도), `PlayerBackpack`(가방 용량), `GrinderMachine`(분쇄 속도, 목재당 돈). `StatType` 값은 에셋에 번호로 저장되므로 지우거나 중간에 넣지 않고 맨 뒤에 추가한다.
- 숫자 줄여 쓰기는 `ShortNumber.Format`(100만 미만은 쉼표, 그 위는 1.25M / 1.5B).

## 세이브

- `persistentDataPath/save.json`, Newtonsoft JSON. 임시 파일에 쓴 뒤 교체해서 쓰다 꺼져도 깨지지 않는다. 읽을 수 없는 파일은 `.broken`으로 복사해 두고 새로 시작한다.
- 저장하는 것: 언어·볼륨·프레임 제한·그래픽 품질, 호스트 세이브(`SaveData.CoopWorld`: 팀 돈, 씨앗, 돈·씨앗 강화 레벨, 벤 나무 수, 쌓인 플레이 시간 `PlaySeconds`(호스트 세션 전체, `PlayClock`), 엔딩을 봤는지 `HasSeenEnding`, 옛 세이브 읽기용 `PrestigeCount`·`IsRerooting`(새로 쓰지 않음, Rerooting은 베는 중으로 읽음), 숲을 다 베어 세계수를 기다리는지 `IsCleared`(심기 연출 중 `Planting`도 여기로 저장돼 다시 열면 세계수부터); 세계수 맞은 횟수는 저장하지 않음). `SaveData`의 `Wood`·`Seeds`·`UpgradeLevels`는 옛 쿼터뷰 값으로 쓰지 않는다.
- 호스트 세이브에는 슬롯이 없다(파일은 `save.json` 하나). 세이브에 이어할 게 있으면(`ICoopWorldStore.HasProgress`) 접속 창에 Continue(이어하기)와 New Game(처음부터)이 보이고, 없으면 Host 하나다. New Game은 확인 창 뒤에 `ICoopWorldStore.ResetWorld()`로 게임 칸(`SaveData.CoopWorld`)만 비우고 저장한 다음 호스트를 연다(언어·볼륨은 그대로, 파일째 지우는 `ISaveService.ResetAll()`은 쓰지 않는다). 참가자는 아무것도 저장하지 않는다.
- 숲은 호스트 세이브에 저장한다(`ForestSaveData`: seed, 배치 버전, 압축한 쓰러짐 비트, 맞은 나무 체력). 배치 버전(`CoopSettings.ForestLayoutVersion`)이 다르면 숲만 새로 깐다. 분쇄기 안 목재도 저장한다(`CoopWorldData.GrinderWood`: `CoopWorldSaver`가 `IGrindZone.ServerSavedStored`로 담고, `GrinderMachine`이 호스트 시작 때 `GrinderHopper.Restore`로 되살린다. 넣은 총량은 늘리지 않아 넣기 소리·튜토리얼이 반응하지 않는다). 바닥 목재·가방은 저장하지 않는다.
- `SaveData`에 `Version`이 있다. 구조를 바꾸면 `CURRENT_VERSION`을 올리고 `SaveService.Migrate`에 옛 버전 변환을 추가한다. 옛 세이브에 있던 다른 값은 읽을 때 무시된다.
- 저장 대상은 `ISaveable`(`Load` / `Write`)을 구현하고 Root에 등록만 하면 `SaveService`가 모두 모아 처리한다.
- 저장 시점: 설정 변경(`AutoSaveManager`), 씬 전환(`SceneLoader`), 앱 종료(`SaveService`).
- 호스트 세이브 저장 시점: `CoopWorldSaver`(협동 씬 진입점, 호스트만)가 `CoopSettings.AutoSaveSeconds`(30초)마다, 강화 구매·엔딩 크레딧 시작 1초 뒤에 저장한다. "엔딩을 봄"(`HasSeenEnding`)은 판이 `Ended`이거나, `Planting` 중 크레딧이 시작돼 걸린 시간이 멈췄을 때(`CoopRunStates.SavesAsEnded`) 남는다. 게임을 끄면 접속이 먼저 닫히므로, 닫히기 직전(`NetworkManager.OnPreShutdown`)에 `ICoopWorldStore.PullLatest`로 값을 받아 두고 `SaveService`의 종료 저장이 그 값을 쓴다. 나가기 직전 저장은 `LeavePresenter`가 한다(끊으면 판 기록이 처음 값으로 돌아가므로 끊기 전에).
- 호스트 세이브 불러오기: 서버가 스폰될 때 `TeamUpgradeSync`(팀 지갑·강화)와 `CoopRunSync`(판 기록)가 `ICoopWorldStore.Snapshot`에서 가져온다.

## 메인 화면 (TitleScene)

게임을 켜면 처음 뜨는 씬(Build Settings 맨 앞). 씬은 메뉴 `REROOT/Build Title Scene`이 만든다(다시 돌리면 새로 만든다). 메인 화면과 로딩 화면 배경은 같은 대표 그림(`Art/Varco/UI/KeyArt_01_Forest`, `KeyArtBuilder`, 메뉴 `REROOT/Build Title Key Art`)이고, 앱 아이콘은 메뉴 `REROOT/Set App Icon`이 넣는다. 켤 때 Unity 로고와 시작 화면 로고는 없고, 창이 하얗게 번쩍이지 않게 번쩍임 경고와 같은 어두운 색만 잠깐 보인다. 이 설정은 메뉴 `REROOT/Set Splash Screen`이 넣는다(둘 다 ProjectSettings라 커밋하지 않는다). 코드는 `Scripts/Title/`, 화면은 `Scripts/UI/`.

| 클래스 | 맡는 일 | 의존 |
|---|---|---|
| `TitleLifetimeScope` | 메인 화면 씬 조립(메뉴 `REROOT/Build Title Scene`이 씬을 만든다) | — |
| `TitlePresenter` | `Play` → 접속 창 열기, `Settings` → 설정 창 열기, `Quit` → `IApplicationQuitter.Quit` | `ITitleView`, `ISettingsView`, `IConnectView`, `IApplicationQuitter` |
| `PhotosensitivityPresenter` | 게임을 켜고 처음 메인 화면이 뜰 때만 번쩍임(광과민성) 경고(`PhotosensitivityPanel`, 메뉴 `REROOT/Build Photosensitivity Warning`)를 덮어 보인다. 아무 키나 클릭으로 넘긴다 | `IPhotosensitivityView`, `ILaunchNotice` |
| `SettingsPresenter` | 설정 창(`ISettingsView`)을 잇는다. 처음엔 숨기고, 지금 볼륨·언어를 그리고, 슬라이더·언어 버튼을 서비스에 반영, 닫기로 숨긴다. 메인 화면과 협동 ESC 메뉴가 같이 쓴다(`Scripts/UI/`) | `ISettingsView`, `ISettingsService`, `ILocalizationService` |
| `ConnectPresenter` | 접속 창(`ConnectPanel`, `IConnectView`): Host·참가 코드 Join을 누르면 "Connecting...", 끊기면 이유를 띄운다. 협동 씬에서 끊겨 돌아왔으면 `ICoopSession.TakePendingMessage()`의 이유와 함께 창을 연다. `Back`은 접속을 멈추고 창을 닫는다. 세이브가 있으면 Continue·New Game(확인 창 Start → 게임 칸만 비움 → 저장 → 호스트, 연이어 눌러도 한 번) | `IConnectView`, `IConnectionService`, `ICoopSession`, `ICoopWorldStore`, `ISaveService` |
| `TitlePanel` (`ITitleView`) | 제목 REROOT와 버튼 세 개 | — |
| `SettingsPanel` (`ISettingsView`) | 음악·효과음 슬라이더, 언어 버튼(English / 한국어), 프레임 제한(60 / 120 / 모니터), 그래픽(낮음 / 중간 / 높음), 닫기. 값은 Root의 `SettingsService`·`LocalizationService`가 저장한다. 메인 화면과 협동 씬이 같은 프리팹 `Prefabs/UI/SettingsPanel`을 쓴다(줄 다시 넣기: `REROOT/Build Settings Panel Rows`) | — |
| `ApplicationQuitter` (`IApplicationQuitter`) | 게임 끄기(에디터에서는 플레이 모드 끝내기) | — |


## 협동 모드 (CoopScene)

1~4인 1인칭 협동 씬이고, 게임은 이 씬 하나로 한다(혼자 해도 호스트 혼자). 메인 화면의 `Play` 접속 창에서 방을 열거나 참가 코드로 들어오면, 호스트가 NGO 씬 관리로 이 씬을 열고 참가자는 따라온다. 나가거나 끊기면 메인 화면으로 돌아간다. 협동 코드는 `Scripts/Coop/`, 수치는 `CoopSettings`(`Data/Coop/`), 프리팹은 `Prefabs/Coop/`.

**네트워크 구조** (Netcode for GameObjects 2.14, Unity Transport, Unity Relay 참가 코드)

| 항목 | 내용 |
|---|---|
| 권한 | 호스트 권한. 피해 판정, 가방, 분쇄, 팀 돈은 서버(호스트)만 바꾼다. 참가자는 요청(RPC)만 보낸다 |
| 접속·씬 이동 | `NetworkManager`는 Root 프리팹 `Prefabs/Core/NetworkManager`(씬 관리 켬, 플레이어 자동 생성 끔)로 씬을 넘어 산다. 메인 화면에서 접속하면 `CoopSessionFlow`가 호스트일 때 `ICoopSceneSwitcher`(`NetworkCoopSceneSwitcher`, NGO `SceneManager.LoadScene`)로 협동 씬을 연다. 참가자는 접속할 때 NGO가 호스트의 씬으로 맞춰 준다(중간 참가 포함). |
| 씬 NetworkObject | `NetworkForest`(숲 seed·타격·스냅샷), `GrinderMachine`(분쇄기), `TeamMoneySync`(팀 돈·씨앗), `TeamUpgradeSync`(팀 강화), `CoopRunSync`(판 흐름), `SkillEffects`(스킬 연출)는 씬에 미리 놓여 있다. NGO 씬 관리가 씬을 열 때 스폰하고 참가자 쪽 것과 맞춰 준다. 새로 놓아도 따로 등록하지 않는다 |
| 플레이어 생성 | `CoopPlayerSpawner`(서버)가 만든다. 호스트는 씬이 열릴 때, 참가자는 씬을 다 불러왔을 때(`SceneManager.OnSynchronizeComplete`). 자리는 `CoopPlayer`가 스폰 뒤에 `ICoopSpawnPoint`로 잡는다 |
| 동적 NetworkObject | `CoopPlayer` 프리팹, `WoodChunk` 프리팹. `NetworkManager` 프리팹 목록에 넣고 `CoopLifetimeScope._injectedPrefabs`에도 넣는다 |
| 프리팹 풀 | `CoopNetworkBootstrap`이 씬 컨테이너를 만드는 자리(빌드 콜백)에서 프리팹마다 `InjectingPrefabHandler`(`INetworkPrefabInstanceHandler`)를 걸고, 씬이 닫히면 뗀다(참가자는 씬을 불러오자마자 다른 사람의 플레이어를 받으므로 `Start`를 기다리지 않는다). 컨테이너로 만들어 `[Inject]`를 넣고, 디스폰되면 풀로 돌려 다시 쓴다. 풀에서 꺼낸 것은 자리를 옮긴 뒤에 켠다 |
| 서버 주기 처리 | `NetworkManager.NetworkTickSystem.Tick` 이벤트(`GrinderMachine`, `WoodRecaller`, `NetworkForest`의 타격 묶음 보내기). `Update`·`ITickable`은 쓰지 않는다 |
| 유물 나무 | 환생(REROOT)은 없다. 숲 배치 때 `RelicLayout`(순수)이 `RelicSettings`(`Data/Coop/RelicSettings_01_Default`: 유물마다 거리·씨앗·체력 배수, 유물 자리에 서는 나무 `Tree` = `Data/Trees/Tree_03_Birch`)의 거리마다 seed로 방향을 골라 그 근처 숲 칸 하나를 유물로 정한다(모든 컴퓨터가 같다). `Forest`가 유물을 알고(`IForest.IsRelic`, `RelicSeedsOf`, `MaxHpOf` = 유물 나무(`Tree`) 체력 × 유물 배수. 유물 자리의 배치는 `TreePlacement.IsRelic`이고 `DataFor`가 유물 나무를 준다. 근처 오브젝트(`TreeSpawner`)와 먼 나무(`ForestInstanceRenderer`)가 같은 모델로 그린다), 유물이 쓰러지면 서버의 `RelicSeedRewarder`가 팀 씨앗을 준다. 찾은 수는 `RelicTracker`(`IRelics`)가 숲 쓰러짐으로 센다(세이브·스냅샷 `Restore` 뒤에는 다시 세기만, 알림·씨앗 없음). 씨앗 합(60)은 씨앗 강화 비용 합과 같아야 한다(`RelicLayoutTests`). 판 상태는 `CoopRunState`(Playing / Cleared / Planting / Ended, `Rerooting`은 옛 세이브용) |
| 스킬 | 서버가 휘두르기마다 `FirstPersonAttack`에서 `SwingContext`를 만들어 등록된 `ISwingSkill`(파편·번개)에 넘긴다. 기본 휘두르기는 `CritChance`로 크게 베기를 한 번 굴려 뜨면 넓이가 `CritMultiplier`배가 된다(`BigSwing`, 순수. 맞은 대상은 모두 치명타). 지금은 이 확률을 올리는 강화가 없다(옛 크게 베기 카드는 긴 자루 한 줄로 합쳤다). 스킬 확률은 `ChanceRoll`, 모든 타격은 `ServerHitDealer` 한 길로 간다. 연출은 `SkillEffects`가 RPC로 모든 화면에 그린다. 정화의 물결(`PlayerCleansingWave`, R)은 휘두르기와 상관없는 액티브 스킬이라 플레이어 프리팹에 따로 있다 |
| 운반 | 목재 회수(`WoodRecaller`, 서버 전용)는 `RecallRatio` 강화로 열리고 `RecallInterval`초마다 접속한 모든 사람 가방에서 비율만큼 꺼내 분쇄기에 넣는다(거리 상관없음, 회수 시각·양 계산은 `WoodRecall`, 순수). 빠질 때 `SkillEffects.PlayWarp` 연출. 순간이동(`PlayerWarp`, Q)은 서버가 판정하고 대기 끝 시각(서버 시간)을 `NetworkVariable`로 나눈다. 둘 다 분쇄기 투입구에 `ServerAdd`로 넣는다 |
| 숲 동기화 | 숲은 정확히 `CoopSettings.TreeGoal`(100만) 그루이고 오브젝트가 아니라 번호로 돈다(`Forest`). 호스트가 seed를 `NetworkVariable`로 나누면 모두 같은 seed로 같은 숲을 계산한다(`ForestGrid` 자리 번호, `ForestPlacement` 배치). 서버가 판정(`ServerHitDealer.DealTree` → `IForest.Hit`)하고 타격(번호·피해)만 보내면 참가자도 같은 `Hit`으로 반영한다. 중간 참가자는 깐 뒤 서버에 스냅샷(압축한 쓰러짐 비트 + 맞은 나무 체력)을 4KB 조각으로 받아(`ForestSnapshotAssembler`) `Restore`한다. 조각이 모이는 동안 온 타격은 보관했다가 적용한다 |
| 팀 지갑·팀 강화 | `CoopLifetimeScope`가 `Wallet`·`UpgradeService`·`StatService`를 등록한다(카탈로그는 `UpgradeCatalog_02_Coop`). `ISaveable`로 등록하지 않는다. 호스트 세이브는 `CoopWorldSaver`가 지갑·강화 값을 모아 Root의 `ICoopWorldStore`에 넣고, 호스트를 열면 `TeamUpgradeSync`가 거기서 불러온다 |
| 팀 돈 | 서버가 팀 지갑(`IWallet.Wood`)을 `NetworkVariable<long>`에 써서 모두 같은 값을 본다(`TeamMoneySync`). 후반에 21억을 넘으므로 돈·강화 비용(`UpgradeData.GetCost`)·세이브(`SaveData.Wood`, `CoopWorldData.Money`)는 `long`, 씨앗은 `int` |
| 팀 강화 | 누가 사든 팀 지갑에서 빠지고 모두에게 적용된다. 참가자는 Tab 강화창에서 구매 요청(카탈로그 번호)만 보내고, 호스트가 `IUpgradeService.TryPurchase`로 산 뒤 요청한 사람에게 결과를 보낸다. 레벨은 카탈로그 순서의 `NetworkList<int>`로 나누고(`TeamUpgradeLevels`), 참가자는 받은 레벨을 자기 협동 `UpgradeService`에 `Load`로 맞춰 화면에 그린다 |
| 강화 값(스킬·운반) | 스킬 확률·세기(`CritChance`, `CritMultiplier`, `DoubleStrikeChance`, `SplinterDamage`, `LightningChance`, `LightningChains`, 길을 여는 도끼 `GiantAxeLength`(0이면 잠김)·`GiantAxeWidth`. `AxeThrowChance`는 자리만 남은 옛 값), 보상(`WoodGain`, `DoubleGoldChance`), 분쇄기(`FeedSpeed`. `HopperCapacity`는 투입구 제한을 없애 쓰지 않음), 드론(`RecallInterval`, `RecallRatio`), 순간이동(`WarpUnlock`, `WarpCooldown`), 시작 돈(`StartingWood`)도 서버가 `Evaluate`로 읽는다. 반경·사거리 같은 스킬 기본값은 `PlayerStatsData`, 드론·순간이동 기본값은 `CoopSettings` |
| 강화 값 | 공격 속도·이동 속도는 서버가 자기 `IStatService`로 계산해 `CoopPlayer`의 서버 쓰기 `NetworkVariable<float>`에 쓰고(스폰 때와 강화가 바뀔 때), 주인은 그 값으로 휘두르고 걷는다. 서버는 `HitRateLimiter`로 `1/공격속도 × CoopSettings.HitRateTolerance`보다 빨리 온 타격을 버린다. 가방 용량(`BackpackCapacity`), 분쇄 속도(`GrindSpeed`), 목재당 돈(`MoneyPerWood`)도 서버가 `IStatService.Evaluate(스탯, CoopSettings 기본값)`으로 읽는다 |
| 필요한 Varco 에셋 | `Art/Varco/`는 깃에 없다. 새로 받은 저장소에서는 분쇄기 모델(`Art/Varco/Machines/Machine_01_LogGrinder.fbx`), 통나무(`Art/Varco/Logs/Log_01_Chopped.fbx`: 바닥 통나무 `WoodChunk`, 분쇄기 더미·날아가는 통나무), 플레이어(`Art/Varco/Player/LowPoly/`: VARCO 소프트 비닐 장난감 같은 둥근 치비, 손은 손가락 없는 둥근 주먹이라 손가락 뼈 없이 휴머노이드 리깅, 원본 그림·FBX `ArtSource/player_v4/`(예전 모델은 귀가 고리처럼 뚫리고 이마가 패여서, 그림에서 귀를 작은 둥근 피부색 혹으로·이마를 매끈하게·옷을 단색으로 고친 뒤 다시 생성). 몸 `Player_LowPoly.fbx`(Humanoid, 10000 삼각형 그대로, 줄이면 각져 보여서 줄이지 않음, 바꿔 넣을 때 아바타 뼈 설정을 새 모델 뼈 위치로 다시 만듦), 처리 순서는 `ArtSource/Scripts/player/` 의 `process_player_lowpoly.py` → `fix_player_weights.py`(VARCO 자동 가중치 손보기: 머리 위쪽은 머리 뼈만, 어깨 둘레는 넓게, 셔츠 허리·띠는 허벅지 대신 엉덩이 뼈를 따르게 해 다리를 움직여도 등 띠가 갈라지지 않게) → 텍스처 `paint_hidden_areas.py`(정면 그림에 안 보이던 팔 윗면·아랫면과 소매의 어두운 긁힘을 둘레 색으로, 뒷머리 끝에 칠해진 피부색(얼굴·귀와 이어지지 않은 작은 피부 덩어리)은 머리카락색으로) → `clean_clothes_texture.py`(몸통·팔은 천마다 한 색으로 칠해 VARCO가 그려 넣은 그늘·얼룩을 지우고 명암은 게임 조명에 맡김, 천 경계는 꼭짓점마다 천 비율을 메시 이웃과 섞은 뒤 면 안에서 보간해 VARCO의 삼각형 톱니 경계를 매끈한 곡선으로, 바지·신발은 같은 천끼리 고르기, 손은 살짝 흐리기) → `smooth_player_body.py`(머리를 뺀 옷 주름을 60번 고름, 천 색 경계 꼭짓점은 고정) → `fix_player_collar.py`(팔을 들 때 소매가 초록 깃을 뚫고 올라오지 않게 깃을 법선 방향으로 밀고, 깃과 바로 아래 셔츠 두 겹의 가중치를 깃 쪽으로 섞음) → `fix_texture_seams.py` 가장자리 2px(머리카락 UV 조각 테두리의 흰 선 지우기, 4px로 하면 입 선까지 지워짐)(`fix_player_shape.py`는 예전 모델의 귀를 바꾸던 것이라 쓰지 않음), 점검 렌더 `inspect_player_pose.py`, 쉬는 자세에서 발이 바닥에 닿도록 `ChibiBody`를 0.165 올림, 몸에 지는 그림자가 계단처럼 깨지지 않게 `Settings/UniversalRP`는 그림자 2단 분할(25%)·부드러운 그림자(낮음), 목 뼈는 머리와 같은 자리라 휴머노이드 매핑에서 뺌, 몸통이 넓어 위팔 내림 한계를 -45°로 줄여 팔이 몸을 뚫지 않게 함), 1인칭 팔 뼈대 `Player_FPArmsRig.fbx`(예전 모델. 1인칭 위치·도끼 각도를 맞춘 이 뼈대를 계속 씀, 팔 메시 재질 `M_Player_LowPoly_Arms`는 옛 몸 UV라 텍스처 없이 소매 크림색 단색), 1인칭 손 `FPHands.fbx`(Blender로 만든 둥근 주먹·엄지, 원본 `ArtSource/Blender/Player_FPHands.blend`, 스크립트 `ArtSource/Scripts/player/make_fp_hands.py`), 재질 `M_Player_LowPoly`(VARCO 원래 텍스처를 2048로 줄여 씀, 노멀맵 없음); 정리 스크립트 `ArtSource/Scripts/player/process_player_lowpoly.py`), 도끼(`Art/Varco/Weapons/Axes/Axe_01_Rustic`~`Axe_04_Heartwood`, 지금은 1단계만 손에 듦. 1단계는 Blender에서 직접 만든 둥근 로우폴리 모델로 원본은 `ArtSource/Blender/Axe_01_Rustic_LowPoly.blend`, 색은 팔레트 텍스처 `Axe_01_Rustic_Palette`), 바닥 질감(`Art/Varco/Ground/`), 땅 소품(`Art/Varco/GroundProps/`: VARCO 3D를 Blender로 줄인 모델, 정리 스크립트 `ArtSource/Scripts/process_prop.py`)가 Missing으로 보이지만 게임 동작은 그대로다. 에셋은 따로 받아 넣는다 |
| 접속 | `IConnectionService`(`RelayConnectionService`)가 호스트 열기·참가·나가기를 맡는다. 호스트가 방을 열면 Unity Relay가 6자 참가 코드를 주고, 친구는 메인 화면 접속 창에 그 코드를 적어 인터넷 너머에서 참가한다(`com.unity.services.multiplayer`, Unity Gaming Services 익명 로그인). 코드는 `JoinCode`가 다듬고 검사한다. 방송 화면에 새지 않도록 HUD에는 띄우지 않고 ESC 화면에만 가린 채(`******`, `JoinCodeDisplay`) 보이며, Show로 잠깐 보이고 Copy로 가린 채 복사한다. 인원 제한은 `LobbyRule`, 끊긴 이유 문구는 `CoopDisconnectReason`("Host left", "Could not connect", "Server is full", "Wrong code", "Online service unavailable") |
| Unity Cloud 연결 | Relay를 쓰려면 Unity 프로젝트가 Unity Cloud 프로젝트에 연결되어 있고(Edit > Project Settings > Services) 대시보드에서 Relay가 켜져 있어야 한다. 연결이 없거나 인터넷이 없으면 "Online service unavailable"이 뜬다. Multiplayer Play Mode 가상 플레이어도 실행마다 다른 익명 프로필로 로그인한다 |
| 세션 끝 | 협동 씬에서 끊기면(나가기, 호스트 종료) `CoopSessionFlow`가 이유를 맡겨 두고 메인 화면으로 돌아가고, 접속 창이 그 이유를 띄운다(내가 나간 것은 이유 없이 닫힌 채). 메인 화면에서의 접속 실패는 접속 창이 바로 띄운다. 다시 호스트를 열면 저장된 숲으로 이어서 하고(없으면 새 seed), 참가하면 호스트의 숲을 받는다. 접속 없이 협동 씬이 열리면 `CoopSceneGuard`가 메인 화면으로 보낸다 |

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
| `LeavePresenter` | — | ESC 메뉴(`LeavePanel`, `ILeaveView`, 화면 가운데 창): 계속하기·설정·메인 메뉴 버튼과 참가 코드 줄(가림·Show·Copy/Copied, 열 때마다 다시 가림). 내 플레이어가 있고 ESC로 메뉴를 열었을 때(`ICoopCursor.IsMenuOpen`)만 보인다(Tab 강화창으로는 안 열림). 계속하기는 `ICoopCursor.CloseMenu`로 게임으로 돌아간다. 설정은 메뉴를 가리고 공용 설정 창만 띄우며, 설정 창을 닫으면 메뉴로 돌아온다. 메뉴가 닫히면 설정 창도 닫는다. 메인 메뉴는 `Shutdown`(메인 화면으로). 호스트가 나가면 참가자는 메인 화면에서 "Host left" |
| `CoopCursorLock` | `ICoopCursor` | 커서 잠금과 ESC 메뉴 상태(`IsLocked`, `IsMenuOpen`). ESC로 메뉴를 열고 닫고(메뉴의 계속하기는 `CloseMenu`), 화면(버튼 밖)을 클릭하면 다시 잠근다. 창은 `OpenWindow`(메뉴 없이 커서만 풂)·`CloseWindow(relock)`으로 알린다. 스스로 닫을 수 없는 창은 `OpenFixedWindow`로 열어 그 위에서도 ESC 메뉴(메인 메뉴·설정)가 열리고, 메뉴를 닫으면 창으로 돌아간다. 창이 열려 있거나 같은 프레임에 닫힌 ESC는 무시한다. 내 플레이어가 없으면 늘 풀려 있다. 계산은 `CoopCursorState`(순수) |
| `CoopUpgradePresenter` | — | Tab 강화창(`CoopUpgradePanel`, `ICoopUpgradeView`). 어디서든 Tab으로 열고 닫는다(게임은 멈추지 않음). 열면 `OpenWindow`로 커서를 풀고, Tab·닫기 버튼·ESC로 닫으면 다시 잠근다(ESC 메뉴는 열리지 않음). 왼쪽 위 돈 상자에 동전 아이콘·금색 팀 돈(사서 줄면 숫자가 튄다)과 팀 씨앗(`ICoopUpgradeView.SetSeeds`). 위에 벤 나무 %와 수(`ICoopRun.TreesFelled`/`CoopSettings.TreeGoal` 1,000,000, 세계수 포함, `ForestProgress`, 소수점 4자리·내림, 0.25초마다 갱신). 왼쪽 상세 칸의 구매 버튼이 `ITeamUpgrades.RequestPurchase`. 마지막 씨앗 탭(분류 `None`)에서는 씨앗 강화를 씨앗만 있으면 언제든 산다(살 수 있는지는 팀 씨앗과 찾은 유물 수 `IRelics.Found`). 씨앗 강화가 선행인 목재 카드는 "OO(씨앗) 구매 시 공개". 팀 골드가 바뀌면 처음은 바로, 그 뒤로는 0.25초마다 모아 그린다(분쇄기가 갈 때 1초에 30번 바뀐다) |
| `CoopHudPresenter` | — | HUD(`CoopHud`, `ICoopHudView`): 팀 돈(숫자 앞에 동전 아이콘, 숫자 길이에 맞춰 붙음), 내 가방(가득 차면 빨강), 가득 찬 채 휘두르면 가운데 안내(`ShowBagFullNotice`), 갈기 안내(참가 코드는 ESC 화면에만). 내 플레이어가 없을 때와 씨앗 심기 연출·크레딧(`Planting`) 동안 숨긴다(스킬 칸·씨앗 칸도 같은 묶음 `Content` 아래라 함께 숨는다) |
| `WarpSlotPresenter` | — | 목재 순간이동(Q) 칸(`WarpSlotView`, `IWarpSlotView`, HUD 왼쪽 아래 모서리(가방은 오른쪽 아래), 메뉴 `REROOT/Coop/Build Warp Slot`). 열렸을 때만 보이고, 쿨타임 동안 0.05초마다 서버 시각으로 덮개 비율(`WarpSlotMath.Shade`, 순수)과 남은 초를 센다(`CooldownSlotBinding`, R 칸과 같이 씀). 덮개는 위에서 시작해 시계 방향으로 밝아진다 |
| `CleansingWaveSlotPresenter` | — | 정화의 물결(R) 칸. 맨 오른쪽, 같은 `WarpSlotView`와 `CooldownSlotBinding`을 쓴다(메뉴 `REROOT/Coop/Build Cleansing Wave Slot`) |
| `GiantAxeSlotPresenter` | — | 길을 여는 도끼(RMB) 칸. 순간이동 칸과 정화의 물결 칸 사이(메뉴 `REROOT/Coop/Build Giant Axe Slot`). 세 칸은 `SkillSlots` 줄에 나란히 있고, 아직 안 연 칸은 자리를 차지하지 않는다 |
| `QuestPresenter` | — | 화면 위 가운데 퀘스트 칸(`QuestBarView`, `IQuestBarView`, 메뉴 `REROOT/Coop/Build Quest Bar`): 크림색 둥근 칸에 키 그림 + 할 일 + (진행/목표). 조작키 안내를 겸한다. 무엇을 보일지는 순수 `QuestGuide`가 고른다: 내가 아직 안 움직였으면(`ILearnedControls`, 저장됨) WASD(`FirstPersonMovement.OnMoveInput`), 아직 안 휘둘렀으면 마우스 왼쪽(`FirstPersonAttack.OnSwing`, 팀이 베기 단계면 그 단계가 대신), 그다음은 팀 튜토리얼 단계(`ITutorial`), 마지막으로 씨앗은 있는데 씨앗 강화를 하나도 안 샀으면 씨앗 탭 안내(`QuestGuide.NeedsSeedUpgrade`, 저장하는 값 없음). 할 일이 바뀌면 칸이 살짝 튀고, 단계를 끝내면 아래에 "+N 골드"가 잠깐 뜬다. 내 플레이어가 없거나, 로딩 중이거나, 엔딩 연출·크레딧 중이거나, 다 끝났으면 숨긴다 |
| `CoopLoadingReporter` | — | 협동 씬 준비를 로딩 화면에 알림(`ILoadingReporter`): 내 플레이어가 생기면, 숲이 서버와 맞춰지고(`IForestSync`, `NetworkForest.IsSynced`) 내 둘레 나무가 다 꺼내져 그려지면(`INearTrees`, `ForestInstanceRenderer.WaitShownAsync`; 에디터에서는 셰이더 준비까지), 닫기 전에 처음 쓰면 끊기는 연출(`IEffectWarmup`: `SkillEffects`·`TreeFellEffectPlayer`·`LogPullPresenter`)을 소리 없이 한 번씩 그려 둔 뒤 |
| `ForestCountPresenter` | — | HUD 나무 수(`ITreeCountView`, `CoopHud`, 돈 아래, 앞에 나무 아이콘): 이번 판에 벤 나무(`ICoopRun.TreesFelled`, 호스트 세이브라 다시 켜도 이어진다) / 최종 목표(`CoopSettings.TreeGoal`, 100만, `1M`처럼 줄여 쓴다) |
| `ForestMapPresenter` | — | M 숲 지도(`ForestMapPanel`, `IForestMapView`, 메뉴 `REROOT/Coop/Build Forest Map` → `Prefabs/UI/ForestMapPanel`). Tab 창처럼 `OpenWindow`/`CloseWindow`, ESC 메뉴가 열려 있으면 안 열림. Tab 강화창과는 하나만 켜진다(서로의 Tab·M 입력을 받으면 커서는 두고 조용히 닫힌다, `CoopUpgradePresenter`도 같음). 그림은 `ForestMapPainter`(숲 칸 하나 = 픽셀 하나, `IForest.OnSpawned`에 전부, `OnTreeFelled`에 한 픽셀, 쓰러진 유물 모음), 좌표는 `ForestMapCoords`(순수). 보이는 범위는 벤 자리 반지름(`ForestMapPainter.ClearedRadius`)과 내 위치로 정하고(`AutoViewSize`, `ViewOf`), 휠로 바꾼다(열 때마다 자동으로 돌아옴). 열려 있는 동안만 `ForestMapSettings.RefreshSeconds`마다 그림 올리기·표시(분쇄기·세계수 `WorldTreeView`·나·다른 `CoopPlayer`·찾은 유물) |
| `CoopRunSync` | `ICoopRun`(자신도 등록) | 판 흐름(숲 나무를 다 베면 `Cleared`, 세계수가 쓰러지면 `ServerPlant(마지막에 친 사람)` → `Planting`(심는 사람·시작 서버 시각을 함께 보냄), 심기 연출이 끝나면 호스트가 `ServerEnd` → `Ended`; `Planting`은 `Cleared`로 저장(`CoopRunStates`)). 에디터 전용 개발 메뉴: 플레이 중 호스트에서 컴포넌트 오른쪽 클릭 → `Dev/Clear Forest (Cleared)`(판 상태만 다 벴음으로), `Dev/Replay Planting`(다 벴음·엔딩에서 심기 연출을 바로 다시, 심는 사람은 호스트), `Dev/Back To Playing`(되돌리기, 자동 저장되므로 시험 뒤 꼭; 엔딩에서 되돌리면 세계수 한 그루를 다시 뺀다, `CoopRunLedger.TryRewind`). 규칙은 `CoopRunLedger`(순수) |
| `EndingPresenter` | — | 엔딩 창(`EndingPanel`, `IEndingView`, 메뉴 `REROOT/Coop/Build Ending Panel`). 이번 세션에 판 상태가 Planting → Ended(씨앗 심기 연출과 크레딧이 끝남)로 바뀔 때만 모두에게 연다(엔딩을 본 세이브로 다시 열면 창 없이 빈 숲에서 이어 한다). 걸린 플레이 시간(`ICoopRun.EndingPlaySeconds`, 크레딧 시작 때 멈춘 값 `EndingClock.Freeze`, 글자는 `PlayTimeFormat`)을 보인다. 계속하기는 창만 닫고, 타이틀로는 `LeavePresenter`와 같은 흐름(호스트는 저장 후 끊기) |
| `EndingCinematicPresenter` | — | 씨앗 심기 엔딩 연출(모든 컴퓨터, 판이 `Planting`일 때). `PlantStartTime`부터 지난 서버 시각으로 같은 장면: 암전(`IScreenFadeView`, `ScreenFadeView` = HUD 캔버스 맨 위 검은 판) → 자리 잡기(각자 자기 플레이어만 `CoopPlayer.EnterCinematic`·`CinematicPlace`, 심는 사람은 조금 떨어진 곳, 나머지는 반원) → 걷기(`CinematicMove`) → 무릎 꿇어 심기(`CoopPlayerAnimator.PlayPlantOnBody`, `Clip_Plant`, 오른손에 씨앗; 늘 정면(카메라)을 보고(`EndingStage.PlanterLook`) 꿇어 앉으면 오른손이 씨앗 자리 땅을 짚도록 서는 곳을 씨앗 자리에서 뒤·왼쪽으로 물린다(`EndingSettings.PlanterStandOff`·`PlanterStandSide`, `PlantClipBuilder`가 클립에서 재서 넣음, `PlantClipReachTests`로 확인); 도끼를 들고 걸어와 무릎 꿇는 시점(`EndingSettings.AxeDownMoment`, `EndingCinematicMath.HasReached`)에 몸의 도끼를 `SetAxeHeld(false)`로 숨기고 `EndingCinematicView.ShowGroundAxe`가 꿇는 곳 오른쪽 땅(`EndingStage.GroundAxeSpot`)에 놓는다. 씨앗은 그 뒤에 오른손에 보인다. `Clip_Plant`는 Blender 동작(`ArtSource/Scripts/plant/make_plant_anim.py`, 0프레임 T자세, `CHECK=1`로 팔다리·몸끼리 겹침 수, `ANALYZE=1`로 프레임마다 팔꿈치·무릎 굽는 방향과 땅 높이, `TWIST=1`로 팔다리 비틀림, `TIMELINE=1`로 앞·옆·비스듬히 연속 그림; IK 극 각도는 손으로 넣지 않고 뼈 방향에서 계산하고 팔 극은 가슴(Spine2)에 붙인다)을 `REROOT/Coop/Build Plant Clip`(`PlantClipBuilder`)이 플레이어 몸에 프레임마다 옮기고 가장 낮은 점을 땅에 붙여 만든다) → 싹 → 초록 물결(`ForestPurifier.SetRing`) → 머묾 → 크레딧(`CreditsPresenter`) → 호스트가 `ServerEnd`. 시간표 `EndingTimeline`, 자리 `EndingStage`, 계산 `EndingCinematicMath`, 수치 `EndingSettings`(`Data/Coop/EndingSettings_01_Default`), 씬 물체 `EndingCinematicView`(연출 카메라·씨앗·싹, 분쇄기 기준). 늦게 들어온 사람은 지금 단계부터, 심는 사람이 나가면 씨앗만 심는 자리에. `Ended`로 다시 열면 싹이 다 자란 채 |
| `CreditsPresenter` | `ICreditsRoll` | 엔딩 크레딧(모든 컴퓨터). 판이 `Planting`인 동안 연출 시간표의 `Credits` 단계(`EndingSettings.CreditsSeconds`, 60초)에 크레딧 화면(`CreditsView`, `ICreditsView`, 프리팹 `Prefabs/UI/CreditsPanel`, 메뉴 `REROOT/Coop/Build Credits Panel`)을 올린다. 그동안 ESC 메뉴를 막고(`ICoopCursor.SetMenuBlocked`, ESC는 `OnBlockedEscape` → 건너뛰기 표), 호스트는 `CoopRunSync.ServerBeginCredits`로 걸린 시간을 멈춰 엔딩을 본 것으로 저장되게 한다. 접속자가 모두 표를 내면(`CreditsRules.ShouldEndEarly`) 호스트가 `ServerEnd`. `IsRolling`이면 `CoopSoundPresenter`가 크레딧 곡(`MusicId.Credits`) |
| `CreditsSkipSync` | `ICreditsSkip` | 크레딧 건너뛰기 표(씬 NetworkObject). 서버가 표를 모아(계산은 순수 `SkipVote`) 지금 접속한 사람 기준 표 수·접속자 수(`Votes`, `Players`)를 나눈다. 접속·끊김 때 다시 센다 |
| `TutorialSync` | `ITutorial` | 팀 튜토리얼(씬 NetworkObject). 규칙은 순수 `TutorialLedger`, 단계(목표·수·보상·영어 글)는 `TutorialSettings_01_Default`. 서버가 숲 나무 쓰러짐(`NetworkForest.OnTreeFelledOnServer`)·분쇄기에 넣은 총량이 늘어난 양(`IGrindZone.FedTotalView`; 안에 든 양은 갈기가 빠르면 안 늘어서 쓰지 않는다)·강화 레벨 오름(`IUpgradeService.OnLevelChanged`)을 세고, 단계를 끝내면 `IWallet.AddWood`로 팀 돈을 넣고 RPC로 알린다. 단계·진행은 NetworkVariable(늦게 들어온 사람도 지금 단계부터), 세이브는 `CoopWorldData.TutorialStep`·`TutorialProgress`(REROOT로 다시 나오지 않음, 처음부터는 다시 나옴). 화면에는 `QuestPresenter`가 퀘스트 칸으로 보인다 |
| `CrewDirector` | — | 일꾼(Crew) 서버 전용 엔트리 포인트. 고용 수(`CrewCount` 스탯, 최대 `CrewSettings.MaxCrew`=5)와 판 상태(순수 `CrewMath.ActiveCount`: `Playing`·`Cleared`만, `Planting`·`Ended`는 0명)에 맞춰 일꾼 프리팹(`Prefabs/Coop/CrewWorker`, 메뉴 `REROOT/Coop/Build Crew Worker`)을 스폰·디스폰한다. 에디터 전용 개발 메뉴 `REROOT/Dev/Crew +1`·`-1`(플레이 중) |
| `CrewWorker` | `ICrewMember` | 일꾼 하나(NetworkObject, 서버만 움직이고 `NetworkTransform`으로 위치·Y 회전을 나눔). 판단은 순수 `CrewBrain`(`CrewState`: 대기 → 나무로 → 베기 → 분쇄기로 → 넣기), 나무 찾기는 `CrewTreeFinder`(`IForest.QueryStanding` 반지름을 넓혀 가며, 순수 `CrewTargetPicker`: 자기에게서 가장 가까운 나무, 예약된 나무는 뺌). 팀 강화 공격력·공격 속도(휘두르기는 공격 속도 × `CrewSettings.SwingSpeedRatio` × (`CrewEfficiency` / 기본 효율)(`CrewMath.SwingRatio`, 작업 속도 강화는 휘두르기만 빠르게), 한 번의 피해는 기본 효율 / 비율(플레이어의 절반)만큼 `CrewMath.TakeDamage`로 소수를 쌓아 정수만 친다. 초당 피해 = 공격 속도 × `CrewEfficiency` × 피해, 기본 `CrewSettings.BaseEfficiency`)·공격 범위·이동 속도·가방을 받고 치명타·스킬은 없다. 피해는 `PlayerCountScaling`으로 나눈다. 노린 나무를 가운데 두고 `QueryHittable` 범위를 `ServerHitDealer.DealTree(CrewIds.ToAttackerId(slot))`로 치고, 가방이 차면 분쇄기 둘레 자기 자리로 와서 `IGrindZone.ServerFeed`로 넣는다(속도는 플레이어 E 넣기와 같은 `FeedRate`) |
| `CrewRoster` | `ICrewRoster` | 서버 일꾼 명단과 나무 예약(둘이 같은 나무로 가지 않게). 공격자 번호 `CrewIds`(`ulong.MaxValue − slot`, 플레이어 clientId와 겹치지 않음)로 일꾼을 찾는다. `WoodChunkSpawner`는 `FellerRoute`로 일꾼이 벤 나무 목재를 그 일꾼 가방에 넣고, `WoodRecaller`는 일꾼 가방도 회수하고, REROOT(`CoopRunSync`)는 `ServerClearAll`로 가방을 비운다 |
| `CrewAnimator` | — | 일꾼 겉모습 애니메이션(몸은 VARCO 치비 나무꾼 Humanoid, 컨트롤러·베기 클립·도끼 `AxeSocket`은 플레이어 것). 휘두르기 횟수·속도·이동 속도를 NetworkVariable로 나눠 모든 화면이 같은 동작을 본다. 화면 밖이면 뼈를 움직이지 않는다 |
| `RelicTracker` / `RelicSeedRewarder` | `IRelics` | 찾은 유물 수(`Found`)·유물 수(`Total`)·찾을 때 알림(`OnFound`: 번호·씨앗·자리). `RelicTracker`는 모든 컴퓨터에서 `IForest.OnTreeFelled`로 세고 `OnSpawned`(세이브·스냅샷) 때 다시 센다. `RelicSeedRewarder`(서버 전용 진입점)는 `NetworkForest.OnTreeFelledOnServer`에서 유물이면 `IWallet.AddSeeds` |
| `RelicHudPresenter` | — | 씨앗 HUD(`RelicHudView`, `IRelicHudView`, 메뉴 `REROOT/Coop/Build Relic Hud`). 골드 아이콘 왼쪽 씨앗 칸은 씨앗이 있거나 유물을 찾은 뒤부터 계속 보인다. `IRelics.OnFound`면 가운데 "Relic found! +N seeds"(2.5초)·씨앗 아이콘이 칸으로 날아감(DOTween). 씨앗 강화를 사라는 안내는 `QuestPresenter`가 한다. 늦게 들어온 사람은 칸만 본다 |
| `UpgradeCardGrid` / `UpgradeCardView` | — | Tab 강화창의 탭·카드(`Scripts/UI/`). 목재 강화를 `UpgradeData.Category`(`UpgradeCategory`: 도끼·스킬·운반·분쇄·돈·일꾼)별 탭에 단계마다 카드 한 장(2열, 세로 스크롤). 카드: 아이콘(없으면 탭 색 동그라미)·이름·레벨·효과·비용, 잠기면 "○○ 구매 시 공개". 탭 배지는 지금 살 수 있는 수(`UpgradeTabBadge`). 카드를 누르면 왼쪽 상세 칸(큰 아이콘·설명·구매 버튼) |
| `UpgradeTreeView` | — | 강화 트리 그리기(지금 쓰는 창 없음, 트리형 창을 다시 쓸 때를 위해 남김, `Scripts/UI/`): 노드 모으기, 선행 연결선, 툴팁. 트리는 가로 스크롤 칸(`TreeViewport`) 안에 있고, 빌더가 `UpgradeTreeFit`(순수)으로 높이를 맞추고 너비는 0.7배까지만 줄인다. 창 어디서 휠을 굴려도 트리가 옆으로 움직인다(`UpgradeTreeWheelScroll`) |
| `ServerHitDealer` | — | 서버 전용 타격 한 길: 나무는 번호로 `DealTree`(치명타 굴림 `PlayerHit.RollDamage` → `IForest.Hit` → `NetworkForest`로 모든 화면에 알림), 나무가 아닌 대상은 `Deal`(`PlayerHit.Deal`). 기본 베기와 스킬이 같이 쓴다. 친 사람(클라이언트 id)을 `TreeFellerLedger`(나무 번호별 마지막에 친 사람, 순수 계산)에 적는다 |
| `SplinterSkill`, `LightningSkill` | `ISwingSkill` | 서버 스킬. 파편(쓰러진 나무 둘레 `SplinterRadius`에 기본 피해 × `SplinterDamage`, `Splinter`. 파편으로 쓰러진 나무도 `SplinterChain` 파도만큼 다시 터지고 휘두르기 한 번에 `SplinterMaxHits` 스탯 그루까지(기본값 `PlayerStatsData.SplinterMaxHits` 60, 마지막 강화가 +800), `SplinterChain`), 번개(확률로 방금 휘두른 범위 바로 바깥에 `LightningTargets` 스탯 줄기가 앞쪽부터 서로 띄워 떨어지고, 줄기마다 둘레 `AttackRadius` × `PlayerStatsData.LightningBlastShare`까지 친 뒤 `LightningChains`번 튐, 자리 고르기는 `LightningTargets` 클래스) (계산은 모두 순수) |
| `SkillEffects` | — | 스킬 연출(씬 NetworkObject). 서버가 부르면 RPC로 모든 화면에 그린다: 번개(`LightningBoltView`, HDR 색이라 블룸으로 빛남, 가는 심 줄기에 넓고 옅은 빛 줄기를 겹쳐 멀리서도 보임, 줄기는 미리 만들어 두고 한 번에 친 줄기는 트윈 하나로 움직여 끊기지 않게 함, 섬광 빛은 광과민성 기준을 넘지 않게 `FlashLimiter`로 0.5초에 한 번까지만 켬), 길을 여는 도끼(`GiantAxeView`), 정화의 물결 고리(`CleansingWaveRingView`), 순간이동 불꽃(파티클, `WarpBurstRule`: 보는 카메라에서 `_warpBurstMinDistance`(4m)보다 가까운 자리에서는 터뜨리지 않는다. 내 몸에서 터지면 눈앞에 네모로 크게 보인다) |
| `AxeTierSource` / `AxeSkinView` | `IAxeTier` | 손에 든 도끼 모양. `AxeTierSource`(씬 싱글턴)는 `StatType.AxeTier`(도끼 구매 카드가 Flat 1씩)를 `IStatService.OnChanged`마다 다시 읽어 `Index`(0 = 녹슨 도끼, `AxeTierMath.ToIndex`로 모델 수 안에 묶음)로 낸다. 강화 레벨은 이미 `TeamUpgradeSync`로 모두에게 같으니 따로 동기화하지 않는다(REROOT·늦게 들어온 사람도 같은 길). `AxeSkinView`는 도끼 소켓(1인칭 팔·몸 `AxeSocket`, `GiantAxeView`)에 붙어 `AxeSkinSettings`(SO, `Data/Coop/AxeSkinSettings_01_Default`)의 모델을 처음 한 번 다 만들어 두고 단계만 켠다. 일꾼은 늘 녹슨 도끼를 든다(도끼 구매는 플레이어 성장감용). 모델 위치는 녹슨 도끼 기준 상대값(소켓마다 녹슨 도끼 자리가 달라서). 들기/숨기기는 `SetHeld` |
| `GrinderHopper`, `GrinderCountView` | — | 분쇄기 투입구(순수 계산, 제한 없음)와 분쇄기 앞판에 붙은 숫자(모든 화면, 양이 바뀔 때만 바꿈) |
| `WoodChunk` | — | 바닥 통나무(서버 물리). 몸통은 Ignore Raycast 레이어, 플레이어 Rigidbody는 이 레이어를 `excludeLayers`로 빼서 차지 않는다. 줍기 트리거는 Default 레이어 자식 `PickupTrigger` |
| `WoodRecaller` | — | 서버 전용 엔트리 포인트. Netcode 틱에서 `WoodRecall.Timer`로 회수 때를 세고, 모든 사람 가방에서 `WoodRecall.TakeAmount`만큼 분쇄기에 넣는다 |
| `GrinderFeedQueue`, `GrinderFeedView` | — | 던져 넣어 날아가는 중인 목재(순수 계산, 도착 시각 = 서버 시간 + `CoopSettings.FeedFlightSeconds`)와 넣기 연출(모든 화면: 넣은 본인 화면은 머리 위 뒤(`_localBackHeight`)에서, 다른 화면은 넣은 사람의 등(가방)에서 좌우 어깨를 번갈아 투입구로 포물선, 작게 시작해 커진다. 풀을 미리 만들어 두고 동시에 날아가는 개수 제한, 그림자 없음. 갈리는 연출은 없다). 날아다니는 통나무는 `FlyingLogDrawer`가 렌더러 없이 직접 그린다(`LogPullPresenter`도 같음. `MeshRenderer`로 두면 켜지고 꺼질 때마다 GPU Resident Drawer가 숲 목록을 다시 만들어 CPU가 뛴다) |
| `PlayerCleansingWave` | `ICooldownSkill` | 정화의 물결(R, 플레이어 프리팹). 마지막 강화(`CleansingWave` 스탯 1 이상)로 열린다. 서버가 쓸 수 있는지(`CleansingWaveRules`, 순수: 판이 `Playing`·`Cleared`, 세계수 구역 밖, 쿨타임) 보고, 누른 자리 둘레 나무를 가까운 순으로 세워(`CleansingWaveQueue`, 순수) 네트워크 틱마다 고리 안에 든 것만 `MaxFellsPerTick`까지 `ServerHitDealer.DealTree`로 쓰러뜨린다. 넘치면 다음 틱. 유물도 한 방에 쓰러진다. 수치는 `CleansingWaveSettings` |
| `CleansingWaveRingView` | — | 초록 고리 연출(모든 화면, `SkillEffects.PlayCleansingWave`). 땅의 띠와 낮은 벽(`CleansingWaveRingMesh`)이 판정과 같은 속도로 퍼진다. 풀에서 꺼내 여러 명이 동시에 써도 된다(`ICleansingWaveCasts`로 시작한 순간을 알려 소리가 난다). 쉬는 고리는 끄지 않고 땅속에 두고, 색은 고리마다 가진 재질에 넣는다(아래 "렌더러 규칙") |
| `PlayerGiantAxe` | `ICooldownSkill` | 길을 여는 도끼(우클릭, 플레이어 프리팹). `GiantAxeLength` 스탯이 0보다 크면 열린다. 서버가 쓸 수 있는지(`GiantAxeRules`, 순수: 판, 세계수 구역 밖, 쿨타임, 가방) 보고, 바라본 쪽 직사각형 길(`GiantAxeLane`, 순수. 줄기가 닿기만 해도 들어가고, 바로 옆에 붙은 나무도 베도록 1m 뒤에서 시작한다)의 나무를 도끼가 박힌 뒤 앞에서부터 `CleansingWaveQueue`로 나눠 쓰러뜨린다. 가방이 가득 차면 쓰지 않고 알림을 띄운다. 수치는 `GiantAxeSettings`(`Data/Coop/GiantAxeSettings_01_Default`) |
| `GiantAxeView` | `IGiantAxeImpacts` | 거대한 도끼 연출(모든 화면, `SkillEffects.PlayGiantAxe`). 지금 도끼 단계 모양(`AxeSkinView`)이 `SideDegrees`만큼 비껴 오른쪽에서 내리찍고, 땅이 갈라지며(`GroundCrackMesh`) 흙먼지가 인다. 박히는 순간(`OnImpact`)을 소리와 약한 화면 흔들림(`HitFeelPresenter`)이 구독한다. 쉬는 도끼·자국도 끄지 않고 땅속에 둔다(아래 "렌더러 규칙") |
| `PlayerWarp` | `ICooldownSkill` | 목재 순간이동(Q, 플레이어 프리팹). 씨앗 강화 `WarpUnlock`으로 열리면 가방 목재를 투입구가 받을 수 있는 만큼 바로 넣는다. 대기 시간은 `CoopSettings.WarpCooldownSeconds` + `WarpCooldown` 강화(`Cooldown`, 순수) |
| `LobbyCamera` | — | 내 플레이어가 생기기 전 화면을 비추는 카메라. 내 플레이어가 생기면 꺼진다 |
| `LocalPlayerRegistry` | `ILocalPlayer` | 내 플레이어(`CoopPlayer`) 기록 |
| `CoopPlayer` | — | 플레이어 프리팹 루트. 내 것일 때만 입력·카메라·AudioListener를 켠다. 스폰 때마다 다시 정한다. 서버가 계산한 공격·이동 속도를 `NetworkVariable`로 들고 있다. 위치는 루트, 방향은 `Body`의 `NetworkTransform`(소유자 권한, `Lerp` 보간)이 보낸다. 엔딩 연출 중(`EnterCinematic`/`ExitCinematic`, 주인만)에는 조작을 풀고 1인칭 카메라·팔을 끄고 내 몸을 보이며, `Camera`는 연출 카메라를 돌려준다(숲도 그 기준으로 그림) |
| `CoopPlayerAnimator` | — | 플레이어 겉모습 애니메이션(`Animations/Player/PlayerAnimator`). 몸(`ChibiBody`, 다른 사람에게 보이고 내 화면에선 그림자만)은 위치 변화로 구한 빠르기를 부드럽게 따라가(네트워크로 몰려 오는 위치에도 끊기지 않게) 대기 상태(`Idle`)와 걷기·달리기 섞기(`Locomotion`)를 오가고(베기는 몸과 1인칭 팔 모두 어깨 뒤로 젖혔다가 45° 대각선으로 내려찍는 `Clip_Chop`. 들기는 1인칭이 화면에 도끼가 보이는 `Clip_AxeCarry`, 몸은 `PlayerBodyAnimator` 오버라이드로 도끼를 옆에 낮게 드는 `Clip_AxeCarryBody`), 1인칭 팔(`Eye/FirstPersonArms`, 내 화면에만. 도끼는 FPS처럼 화면 오른쪽 아래에 두고 손잡이 축으로 30° 돌려 날이 앞을 보게 했다. 뼈만 움직이고 몸 메시는 끄며, 오른손 뼈에 붙인 둥근 주먹 `FP_RightHand`가 도끼 손잡이를 쥔다)과 몸 모두 휘두를 때 베기를 처음부터 튼다. 휘두르기는 주인 쓰기 `NetworkVariable<int>` 횟수로 다른 컴퓨터에 알린다. 계산은 `PlayerAnimationMath`(순수) |
| `FootGrounder` | — | 몸(`ChibiBody`)의 디딘 발을 땅에 붙인다(모든 화면). 매 프레임 애니메이션 뒤에 가장 낮은 발바닥(모델에서 뽑아 프리팹에 넣은 자리)을 찾아 몸 높이만 맞춘다. 계산은 순수 `FootGrounding`. 몸 모델을 바꾸면 발바닥 자리(`_soles`)도 다시 뽑는다 |
| `FirstPersonLook`, `FirstPersonMovement`, `FirstPersonAttack` | — | 시점, 이동과 점프(스페이스, `FirstPersonJump` 계산: `PlayerStatsData` 높이·공중 중력 배율로 붕 뜨게, 착지 직전·발 뗀 직후 누름도 받음, 위치는 NetworkTransform이 보내 네트워크 일 없음, 점프·착지 소리는 내 화면만), 베기(서버에 타격을 보내고 서버가 판정, 가방이 가득 차면 휘두르기는 하되 서버가 타격을 무시하고 HUD 가운데에 안내가 뜸, 휘두르기 시작을 `OnSwing`으로 알림). 계산은 `LookAngles`, `LookDeltaFilter`(한 프레임에 누적되어 오는 마우스 값에서 늘어난 만큼만), `FirstPersonMove`, `HitRateLimiter`(서버 타격 간격 검사)(모두 순수) |
| `CoopSpawnPoint` | `ICoopSpawnPoint` | 플레이어가 서는 자리(`SpawnOffset`) |
| `NetworkForest` | `IForestSync` | 숲 seed·타격·스냅샷 동기화(`IsSynced`: 호스트는 숲을 깔면, 참가자는 스냅샷을 받으면(깨져도) true), 쓰러짐을 서버에서 한 번만 알림(`ForestState.ApplyDamage`가 쓰러뜨리는 타격에서만 알린다). 호스트는 스폰될 때 호스트 세이브의 숲으로 `Restore`한다. 스냅샷은 참가자 한 명에게 세션당 한 번만 보낸다. 타격은 바로 보내지 않고 `ForestHitBatch`(순수)에 모았다가 서버 네트워크 틱마다 RPC 하나에 `CoopSettings.HitBatchSize`개씩 보낸다(스냅샷을 보내기 전에도 먼저 비운다) |
| `TreeFellEffectPlayer` | — | 쓰러진 나무를 튀겨 올리고(`TreePopRenderer`) 먼지·부스러기 파티클을, 안 쓰러진 타격이면 나무 조각을, 치명타면 금빛 불꽃을 튀긴다(모든 화면). 파티클은 종류마다 시스템 하나(`ParticleBurst`)가 모든 자리에서 뿜고, 한꺼번에 뿜는 수는 `MaxBursts`까지다. 수치는 `TreeFellEffect`(`Data/Coop/TreeFellEffect_01_Pop`) |
| `TreePopRenderer` | `IDisposable` | 베인 나무가 내 반대쪽으로 튀어 오르며 구르다 작아져 사라지는 모습. 나무마다 오브젝트를 만들지 않고 같은 모델끼리 `Graphics.RenderMeshInstanced`로 한 번에 그린다(동시에 `PopMaxCount` 600그루). 곡선은 순수 `TreePopCurve`. GPU Resident Drawer를 안 거쳐 메시 단계가 저절로 안 낮아지므로, 순수 `TreePopDetail`이 거리(`PopDetailDistances`)와 한꺼번에 튀는 수(`PopCrowdCount`)로 단계를 고른다. 그림자는 첫 거리 안쪽만 |
| `HitFeelPresenter` | `IStartable`, `IDisposable` | 내 도끼의 손맛(내 화면만): `FirstPersonAttack.OnStrike` 직후 내 사거리 안에서 맞은 나무가 있으면 1인칭 팔이 잠깐 멈칫한다(`CoopPlayerAnimator.HitStop`). 나무를 벨 때 화면은 흔들지 않고, 길을 여는 도끼가 박힐 때만 약하게 흔든다(`FirstPersonLook.Kick`). 계산은 순수 `HitFeel`, 수치는 `HitFeelSettings_01_Default` |
| `WoodChunkSpawner` | `IWoodChunkSpawner`, `IStartable` | 서버 전용. 나무가 쓰러지면 목재를 마지막에 친 사람의 가방에 용량을 넘어도 전부 넣고(`TreeFellerLedger`, `PlayerBackpack.ServerAddAll`), 친 사람이 나갔을 때만 밑동에서 목재 조각으로 튀어나오게 한다. 정화의 물결(R)로 쓰러뜨린 나무만 가방 대신 분쇄기(`IGrindZone.ServerAdd`)로 바로 보낸다(`TreeFellerLedger`가 마지막 타격이 물결인지 함께 적고 `FellerRoute`가 고른다). 바닥 한도(`FloorWoodLedger`)를 넘으면 오래된 조각부터 치운다. 보상량은 `IStatService`와 `PlayerCountScaling` |
| `WoodChunk` | — | 바닥 목재 하나. 서버가 물리를 계산하고 줍기를 판정한다. 양은 스폰 도중(`OnNetworkSpawn`)에 `IWoodChunkSpawner.ServerTakePendingAmount`로 정해 스폰 메시지에 실린다. 레이어 2(Ignore Raycast): 베기 판정은 `IDamageable`이 없어 건너뛰고, 레이어는 다시 줍기 검색과 줍기 트리거의 excludeLayers에 쓴다 |
| `PlayerBackpack` | — | 개인 가방(기본 용량 `CoopSettings.BackpackCapacity` 100 + 팀 강화 `BackpackCapacity`, `Backpack` 순수 계산). 서버만 담고 꺼낸다. 용량이 늘면 발밑 조각을 다시 줍는다. 디스폰되면 들고 있던 목재를 그 자리에 떨군다 |
| `LogPullPresenter` | `IStartable`, `IDisposable` | 통나무 빨려 들어오기(내 화면에서만, 네트워크 없음). 내 가방 개수가 늘면 근처(`LogPullSettings.PullRadius`)에서 막 쓰러진 나무(`IForest.OnTreeFelled`) 자리에서 작은 통나무가 카메라 아래로 날아온다. 고르기는 순수 `LogPullPlanner`(가까운 순으로 가방이 는 양이 덮는 그루만 맞춰 남·일꾼이 벤 나무를 거르고, 최대 `MaxLogsPerPull`, 더 많으면 크기를 키움. 호스트는 나무마다 가방이 바뀌어 기다림은 하나만 두고 는 양을 모음), 풀은 `ObjectPool`, 움직임은 DOTween, 소리는 `SoundId.Feed`. 수치는 `Data/Coop/LogPullSettings_01_Default` |
| `GrinderMachine` | `IGrindZone` | 분쇄기. 넣기와 갈기가 나뉜다: 범위 안에서 E를 누른 사람의 가방 목재를 비거나 범위를 나갈 때까지 던져 넣고(`FeedRequest`)(속도는 `FeedRate`: 가득 찬 가방을 `CoopSettings.FeedEmptySeconds`초 안에 비우는 속도 × `FeedSpeed` 배율, 날아가는 동안 `GrinderFeedQueue`에 있다가 도착하면 투입구 `GrinderHopper`로, 제한 없음), 서버 틱마다 투입구 목재를 혼자 갈아(`Grinder`) 팀 돈에 더한다(기본 속도 `CoopSettings.GrindWoodPerSecond`에 `GrindSpeed` 배율, 접속 인원별 배율 `GrindSpeedByPlayers`(`PlayerCountScaling.Pick`); 골드는 `GoldPayout`이 `MoneyPerWood`의 소수 몫을 넘겨 가며 계산하고 `DoubleGoldChance`면 그 몫이 두 배). 회수·순간이동은 `ServerAdd`, REROOT는 `ServerClear`. 연출은 `GrinderEffectView`(롤러 회전만)·`GrinderFeedView`(`PlayFeedRpc`, 한 사람당 0.12초마다 모아서 보낸다), 숫자는 `GrinderCountView` |
| `TeamMoneySync` | `ITeamMoney` | 팀 돈 동기화 |
| `TeamUpgradeSync` | `ITeamUpgrades` | 팀 강화 동기화. 호스트를 열면 팀 지갑·강화를 호스트 세이브에서 불러오고, 레벨 목록을 나누고, 구매 요청을 받아 결과를 요청한 사람에게 보낸다(`UpgradePurchaseResult`) |

- 새 협동 클래스도 매니저·세이브·풀을 새로 만들지 않고 위 클래스에 붙인다. 네트워크가 필요 없는 계산은 순수 클래스로 빼서 EditMode 테스트를 쓴다.
- 협동 모드 세이브는 호스트 세이브 하나다(세이브 절). 새 값을 이어받게 하려면 `CoopWorldData`에 넣고 `CoopWorldSaver.Capture`와 불러오는 쪽을 고친다.
- 협동 강화 추가: 새 `UpgradeData`(`Data/Upgrades/Coop/`)를 `UpgradeCatalog_02_Coop`에 넣고, 같은 종류의 다음 단계는 앞 단계를 선행으로 건다. 다른 강화를 모두 끝까지 사야 열리게 하려면 `UpgradeData.RequiresMaxedPrerequisites`를 켠다(지금은 쓰는 강화가 없다. 켜면 빠진 선행을 검사가 경고). 목재 강화는 `Category`(탭)도 정한다(없으면 검사가 경고). `REROOT/Coop/Build Upgrade Panel`이 `Prefabs/UI/CoopUpgradePanel`(돈 강화는 탭마다 카드, 씨앗 강화는 마지막 씨앗 탭)을 다시 만든다. 그 뒤 `REROOT/Validate Upgrade Tree`(프리팹의 두 화폐 카드를 카탈로그와 맞춤).


## 씬 오브젝트 (MonoBehaviour)

- 숲(100만 그루, 오브젝트 없음): `Forest`(`IForest`, `CoopLifetimeScope`)가 번호로 돈다. 나무 수는 `CoopSettings.ForestTreeCount`(= `TreeGoal` − 1 = 999,999). 세계수가 100만 번째 나무다.
  | 클래스 | 하는 일 |
  |---|---|
  | `ForestGrid` | 자리 격자(간격 `TreeSpacing` 2.5m, 가운데 `TreeClearRadius` 14m 비움). 한 변 N(홀수)칸, 자리 번호 = 칸(청크, `TreeChunkCells` 20×20) 번호 × 칸당 자리 + 칸 안 순서. 넘치는 자리는 바깥 고리에서 뺀다. `QuerySlots`로 범위 질의 |
  | `ForestPlacement` | seed와 번호로 위치·방향·크기·종류(`TreePlacement`)를 계산(정수 해시, 저장·전송 없음). 종류 경계는 `StageTreePicker`(격자 전체 경계 `ForestGrid.Area`) |
  | `ForestState` | 쓰러짐 비트(100만 = 125KB) + 맞은 나무 남은 체력(`Damaged`) |
  | `ForestBitCodec` | 쓰러짐 비트 런 길이 압축(저장·스냅샷) |
  | `Forest` | `Spawn`/`Restore`(연출 없이), `Hit`(서버·참가자 같은 길, `OnTreeHit`/`OnTreeFelled`는 쓰러지는 순간), `QueryStanding`, `QueryHittable`(줄기 반지름 `TreeTrunkRadius` × 크기) |
  | `TreeSpawner` | 가까운 나무로 길을 막는다: 보는 위치(내 플레이어, 없으면 로비 카메라) 둘레 `ForestRenderSettings.ColliderRadius`의 서 있는 나무(`NearSet.Compute`) 자리에 `TreePool`의 콜라이더를 세운다(한 프레임에 `CollidersPerFrame`개까지). 모습은 그리지 않는다. 쓰러지면 바로 돌려준다 |
  | `TreePool` | 나무 프리팹의 캡슐만 베낀 콜라이더 풀(렌더러 없음) |
  | `ForestInstanceRenderer` | 보이는 거리(`ViewDistance` 150m)까지의 모든 나무(가까운 나무 포함)와 소품 거리(`GroundPropDistance` 70m) 안 땅 소품을 그린다. 나무마다 `ForestRendererPool`에서 렌더러 하나를 꺼내 두고, 가까운 칸부터 한 프레임에 `TreesPerFrame`그루씩 세우고 거둔다(로딩 중에는 `LoadingTreesPerFrame`). `INearTrees`로 로딩 화면에 다 보였다고 알린다. 그 너머는 거리 안개(`FogStart`~`FogEnd`)가 가린다 |
  | `ForestModel`, `ForestModels` | 플라이웨이트: 프리팹마다 메시·정화 재질·기준 행렬을 하나만 만들어 모든 나무·소품이 나눠 쓴다. 한 그루는 위치만 따로 가진다 |
  | `ForestRendererPool` | 모델마다 렌더러 풀(위치 + `MeshRenderer`만 있는 오브젝트). 렌더러라서 GPU Resident Drawer(`Assets/Settings/UniversalRP`)가 한 그루씩 화면 밖(프러스텀 컬링)과 가려짐(GPU 오클루전 컬링)을 빼고 거리에 맞는 메시 LOD로 묶어 그린다. 돌려받은 렌더러는 끄지 않고 땅속(`PARKED`)으로 옮긴다. 먼 나무·소품은 자동 단계보다 더 단순하게(`FarTreeLodBias`, `GroundPropLodBias`). 나무·소품 모델은 임포트 설정의 Generate Mesh LODs를 켜야 한다 |
  | `GroundPropPlacement` | 땅 소품(풀·고사리·돌·그루터기) 배치. seed와 칸 번호만으로 계산한다(저장·전송 없음). 나무 자리마다 확률(`GroundPropKind.ChancePerSlot`)로 한 종류를 골라 그 나무 밑동 둘레에 놓고, 이웃 줄기 안이면 건너뛴다. 가운데 빈터에는 `InClearing` 종류(풀)만. 쓰러짐과 상관없이 늘 같은 자리, 콜라이더 없음. 종류 목록은 `ForestRenderSettings.GroundProps`(프리팹 `Prefabs/GroundProps/Prop_##_*`) |
  | `Trees` | 나무 프리팹 표시와 길 막는 캡슐 모양(보이기·판정 없음) |
  | `TreeHitReactor` | 맞은 나무의 번쩍임·흔들림. 맞은 시각을 숲 칸 텍스처(`_TreeHitTimes`, 자리는 순수 `TreeHitMap`)에 적으면 정화 셰이더(`PurifyHitReaction.hlsl`)가 그 나무만 흔들고 번쩍이게 한다. 나무마다 오브젝트·재질을 바꾸지 않는다. 수치는 `HitFeelSettings` |
  | `ForestSaveData` | 호스트 세이브의 숲(`CoopWorldData.Forest`). `CoopWorldSaver`가 채우고 `NetworkForest`가 스폰될 때 `TryRestore` |
  | `ForestSnapshotAssembler` | 중간 참가 스냅샷을 묶고(`Pack`) 4KB로 나누고(`Split`) 다시 모은다. 옛 seed 조각은 버리고, 모이는 동안 온 타격은 보관 |
- 협동 씬 바닥(`Floor`)은 숲보다 조금 넓고(약 2.55km), 숲 바깥 네 변에 보이지 않는 벽(`ForestBoundary`)이 있다. 재질은 `Art/Varco/Ground/M_Ground_01_ForestFloor`(풀·흙 그림 질감을 8m마다 반복, 약 82m 주기 큰 얼룩(디테일 맵 타일 31, 세기 1.6)을 곱해 반복이 덜 보이게).
- 숲 정화(협동 씬): 숲이 보라로 오염돼 있다가 벤 비율만큼 연두로 돌아온다. 숲 나무(`ForestRendererPool` 렌더러)·땅 소품·바닥(`Floor`)은 셰이더 `REROOT/Purify`(`Art/Shaders/Shader_01_Purify`, URP Lit 복사본, 앞쪽 패스만 `PurifyForwardPass.hlsl`이 albedo를 물들임)로 그린다.

  | 이름 | 하는 일 |
  |---|---|
  | `PurifySettings` (`Data/Coop/PurifySettings_01_Default`) | 정화 셰이더 에셋과 빌드용 대리 재질(`Art/Shaders/Variants/M_PurifyVariant_##`, 숲 재질 키워드 조합마다 하나, GPU 인스턴싱 켬(쓰러지는 나무 `TreePopRenderer`의 인스턴싱 변형을 빌드에 남김), `REROOT/Coop/Build Purify Variants`로 다시 만듦 — `Shader.Find`만 쓰면 빌드에서 셰이더·변형이 빠짐), 오염 색, 가운데 오염 정도(`NearCorruption`), 가장 짙어지는 거리(`FarDistance`), 다 베었을 때 정화 정도(`MaxPurity`), 엔딩 초록 원 가장자리(`RingEdge`), 오염된 안개색, 오염된 하늘(`CorruptSkyTint`·`CorruptSkyGround`·`CorruptSkyExposure`·`CorruptSkyThickness`, 두께가 1.3을 넘으면 지평선이 노래짐), 바닥 세기 배율(`FloorStrength` 2: 바닥은 넓고 단조로워 더 진하게, 셰이더 재질 값 `_PurifyStrength`, 재질 값 묶음은 `PurifyLitInput.hlsl`) |
  | `PurifyMath` | 순수 계산(셰이더와 같은 식): `Purity`(벤 비율 × 최대), `DistanceCorruption`, `RingFactor`, `Corruption`, 엔딩 뒤 원 반지름 `FULL_RING` |
  | `PurifyMaterials` | 원본 재질(Art/Varco, 깃 밖)은 두고 실행 중 정화 복제본을 원본마다 하나씩 만든다(`Get`, `Apply`). URP Lit 재질만 바꾼다. `ForestModels`·`ForestPurifier`가 같은 복제본을 쓴다 |
  | `ForestPurifier` | 엔트리 포인트: 숲 새로 깔림·나무 쓰러짐·판 상태마다 전역 셰이더 값(`_PurifyCenter`, `_PurifyPurity`, `_PurifyRingRadius` 등)과 안개색(오염 안개 → 씬 안개색, 다 베어도 절반만)과 하늘(씬 하늘 재질의 실행 중 복제본: `_SkyTint`·`_GroundColor`·`_Exposure`·`_AtmosphereThickness`를 `PurifySettings`의 탁한 보라 값에서 씬 값으로, 안개와 같은 정도. 하늘 재질 에셋은 그대로)을 갱신. 판이 `Ended`면 완전히 정화. 엔딩 물결은 `SetRing(반지름, 진행)`: 진행만큼 안개·하늘도 맑아진다 |
  | `WorldTreeSettings` (`Data/Coop/WorldTreeSettings_01_Default`) | 세계수 높이(300m), 보라 안개 반지름(150m = 숲 북쪽 끝에서 세계수까지), 안개 받는 정도(0.35), 알림 거리(안개 경계에서 40m), 확인 간격(0.25초), 안개 색(알파 0.75), 묻는 깊이(25m, 뿌리가 땅에 닿게), 표시 반지름(3m), 사람당 타격 수(10), 흔들림(0.6도, 0.35초) |
  | `WorldTreeView` (씬 `WorldTree`) | 세계수 모델(`Model`, 원본 `Art/Varco/Trees/Tree_11_WorldTree`, X −90°로 세움)과 보라 안개 덩어리(`Mist`, 구 3개, 셰이더 `REROOT/PurpleMist` = `Art/Shaders/Shader_02_PurpleMist`, 재질 `Art/Materials/Mat_01_PurpleMist`)와, 시작 자리에서도 숲 위로 목표가 보이게 세계수 가운데에 세운 얇은 보라 빛기둥(`Beam`, 원기둥 2개에 같은 안개 재질, 반지름 9m·높이 1000m에서 옅어져 사라짐, HDR 색이라 블룸으로 빛남, 값은 `WorldTreeSettings`의 `Beam*`), 모델 모양 그대로 부딪힘(`Model` 자식의 MeshCollider), 정면 눈높이의 빛나는 표시(`Mark`, 재질 `Art/Materials/Mat_03_WorldTreeMark`, 다 벤 뒤에만 보임), 안개 속 보이지 않는 벽(`ForestBoundary/Wall_North_Mist`, 북쪽 벽 가운데 320m), 세계수 땅·둘레 보이지 않는 벽(`Zone`: `Ground` 320×300m, 재질 `Art/Materials/Mat_02_WorldTreeGround` = 숲 바닥 복사본, `Barrier_West`·`East`·`North`; 안개 반지름 150m 기준으로 씬에 놓음) |
  | `WorldTreePresenter` | 엔트리 포인트: 숲이 깔릴 때마다 숲 북쪽 끝 너머(`WorldTreeMath.PositionFor`)에 세우고, 정화 복제본을 끼워 안개를 덜 받게(재질 값 `_PurifyFogScale`) 한다. 그림자 없음, 판이 `Cleared`·`Ended`면 안개 덩어리와 안개 속 벽을 걷는다(`SetPassable`). 빛나는 표시는 `Cleared`일 때만 보인다. `Ended`면 세계수 모델을 치운다(`SetModelVisible`, 부딪힘도 함께). 쓰러지는 모습은 `Planting` 동안 `EndingCinematicPresenter`가 맡는다: 어두워지는 동안 `WorldTreeSettings.FallDegrees`(35도)까지 넘어가고 까만 화면부터 없다(`EndingCinematicMath.WorldTreeFall`·`IsWorldTreeGone`). 세계수 땅도 정화 복제본(바닥 세기) |
  | `WorldTreeZoneWatcher` | 서버 엔트리 포인트: 확인 간격마다 접속한 플레이어가 숲을 다 벤 뒤(`Cleared`·`Ended`) 세계수 구역(`WorldTreeZone.IsPlain`, 안개 반지름 안; 원이 벽 앞 숲 쪽으로 11m 들어오므로 베는 중에는 끔) 안인지 `CoopPlayer.ServerSetPlainZone`으로 알린다. 구역 안(`CoopPlayer.IsInPlainZone`)은 강화 없이 기본 공격 속도·이동 속도, `FirstPersonAttack`은 숲 나무·스킬 대신 세계수만 친다(가방이 차도) |
  | `WorldTreeSync` (씬 NetworkObject `WorldTree`) | 서버: 숲을 다 벤 뒤 기본 사거리 끝이 빛나는 표시(표시 반지름 + 타격 범위, `WorldTreeZone.HitsMark`)에 닿으면 센다(`WorldTreeHitLedger`, 접속 인원 × 사람당 타격 수면 쓰러짐, 마지막에 친 사람 기억) → `CoopRunSync.ServerEnd`. 맞을 때마다 모두에게 RPC: 흔들림(DOTween, 마지막 한 방은 없음) + 나무 소리. 개발용 컨텍스트 메뉴 `Dev/Warp Everyone To World Tree`(에디터 전용): 모두를 표시 앞으로 옮긴다(`CoopPlayer.TeleportRpc`) |
  | `WorldTreeGatePresenter` | 엔트리 포인트: 숲을 다 베기 전에 내 플레이어가 안개 경계에 다가가면(`WorldTreeGate`, 들어오는 순간에만) HUD 가운데에 "숲을 모두 베어야 들어갈 수 있어요 (남은 나무 N그루)"(`ICoopHudView.ShowGateNotice`). 막는 것은 짙은 안개 속 보이지 않는 벽(`ForestBoundary/Wall_North_Mist`) |
- 세계수(협동 씬): 숲 북쪽 끝(시작 자리 정면) 너머에 시작부터 보인다. 숲 남쪽 끝 모서리(약 3km)에서도 보이게 플레이어·로비 카메라 `farClipPlane`은 3200. 정화 빌드 대리 재질에 세계수 재질 키워드(`_NORMALMAP`)도 들어간다(`PurifyVariantBuilder`).
- 화면(협동 씬): 하늘은 `Art/Materials/M_Sky_01_Forest`(Skybox/Procedural), 안개색은 그 하늘의 지평선 색(거리는 `ForestInstanceRenderer`가 `ForestRenderSettings.FogStart`/`FogEnd`로 맞춤). 후처리는 씬의 `GlobalVolume` + `Data/Rendering/VolumeProfile_01_Coop`(톤매핑 Neutral, 블룸, 색 보정, 비네트), 로비 카메라와 플레이어 카메라(`CoopPlayer`의 `Eye`)에 후처리를 켰다. 빛나는 연출(번개·도끼 꼬리·치명타 불꽃)은 `Particles/Unlit` 더하기 재질에 1보다 큰(HDR) 색을 줘서 블룸으로 빛나게 한다
- `StageData` (`Data/Stages/Stage_##_*`): 숲 하나의 나무 2종(`PrimaryTree`, `SecondaryTree`), 바깥 구역 넓이 비율(`SecondaryRatio`), 경계 굴곡(`BorderWobble`), 거리별 오염 나무(`_corruptedTrees`: 시작 거리·나무, 경계에서 섞이는 거리 `CorruptedBlend`). 오염 단계는 `CorruptedTreePicker`(순수)가 거리와 나무마다 정해진 값으로 고르고 `Forest.PlacementOf`가 `TreePlacement.Corruption`에 적는다. `DataFor`는 오염 나무를 주지만 체력·보상은 원래 2종의 값을 쓴다. 협동 숲은 `CoopSettings.TreeLayoutStage`를 쓰고, 지금은 두 번째 나무와 오염 나무를 비워 버드나무 하나만 선다(유물 자리는 `RelicSettings.Tree`).
- **렌더러 규칙:** 숲이 서 있는 동안 `MeshRenderer`를 켜고 끄거나(`enabled`, `SetActive`, 생성·파괴) `SetPropertyBlock`을 매 프레임 부르지 않는다. GPU Resident Drawer가 그때마다 숲 전체의 그리기 목록을 다시 만들어 CPU가 튄다. 치울 때는 땅속(`ForestRendererPool.PARKED`)으로 옮기고, 색은 그 렌더러만 쓰는 재질에 넣고, 잠깐 나오는 것은 렌더러 없이 `Graphics.RenderMesh`로 그린다(`FlyingLogDrawer`, `TreePopRenderer`).
- 타격 공통: 범위 안 대상 찾기는 `DamageableQuery`, 대상 하나 때리기(치명타 굴림 `CriticalHit`·피해·`DamageHit`)는 `PlayerHit.Deal`(`DamageHit.IsFelled` = 이 타격으로 쓰러졌는지).
- `AudioPlayer` (`IAudioService`, Root, `AudioSettingsBinder`가 설정 볼륨을 넣는다): 배경음 1채널, 화면 전체 효과음(`PlaySfx`), 위치 효과음(`PlaySfxAt`, 3D, 거리에 따라 곧게 줄어든다) 채널. 위치 채널은 `VoicePicker`(순수)가 돌려 쓰고, `SoundLibrary`에서 `HoldsVoice`를 켠 스킬 소리는 끝날 때까지 채널을 지킨다(나무가 한꺼번에 쓰러져도 묻히지 않게). 소리 파일·볼륨·3D 거리는 `SoundLibrary`(`Data/Audio/`). 협동 씬에서 무엇을 언제 틀지는 `CoopSoundPresenter`가 정한다: 숲 배경음(내 플레이어가 생긴 뒤부터, ESC 메뉴에서 작게), 나무 찍기·쓰러짐(`IForest.OnTreeHit`, 나무 위치), 길을 여는 도끼·정화의 물결(쓴 사람 자리), 분쇄기 투입(`IGrindZone.FedTotalView` 증가, 투입구 위치), 내 휘두르기, 강화 구매 성공(팀 돈 증가는 분쇄 중 계속 울려 소리를 내지 않는다). 메인 화면 배경음은 `TitleSoundPresenter`(`MusicId.Title`).
- 언어: 고정 글자(버튼·제목)는 `LocalizedText`(영어 원문을 들고 있음)를 붙이고, 그 화면 뷰가 `[Inject] Construct(ILocalizationService)`에서 `LocalizedText.BindAll(this, ...)`로 묶는다. 코드가 쓰는 글자(비용, 강화 이름·설명, 안내 문구)는 뷰가 `ILocalizationService.Text`/`Format`으로 직접 바꾼다. 한글은 `Art/Varco/Fonts/NotoSansKR/`의 Noto Sans KR(OFL, 동적 TMP 글꼴)을 Cinzel·Nunito의 대체 글꼴로 걸어 나온다(외부 글꼴이라 깃 제외, 따로 공유).
- UI 스타일: 어두운 카드 + 상태별 색 테두리 + 금색 강조. 스프라이트는 `Art/UI/`(직접 그린 것이라 깃에 올린다), 글꼴은 제목 Cinzel·본문 Nunito(Google Fonts, OFL)로 `Art/Varco/Fonts/`에 둔다(외부 에셋이라 깃 제외, 따로 공유). 강화 노드는 `UpgradeNodeView`가 테두리 색·레벨 점·비용을 그리고, 선행 강화를 산 연결선은 금색으로 칠한다. 에디터 메뉴가 만드는 UI는 `EditorUiFactory`로 같은 모양을 맞춘다.

## 개발용 메뉴 (에디터 전용, 빌드에 없음)

| 메뉴 | 하는 일 |
|---|---|
| `REROOT/Dev/Save/Forest 10~95%` | 플레이 모드가 아닐 때 호스트 세이브(`save.json`)의 숲을 가운데에서 가까운 나무부터 그만큼 쓰러진 상태로 바꾼다(`DevForestCut`, 새로 쓰러진 유물 씨앗은 더함). 고치기 전 세이브는 `persistentDataPath/dev-backup/`에 남는다. 그 뒤 호스트로 이어하기 |
| `REROOT/Dev/Save/Reset Gold Upgrades` | 세이브의 골드 강화만 0으로(씨앗 강화·골드는 그대로) |
| `REROOT/Dev/Gold x10` | 플레이 중 호스트 팀 골드를 10배로(적어도 +10,000, `TeamMoneySync`) |
| `TeamMoneySync` 오른쪽 클릭 `Dev/Gold +10,000` / `Dev/Gold x10` / `Dev/Seeds +10` | 플레이 중 호스트의 팀 골드·씨앗을 늘린다(호스트 세이브에도 저장된다) |
| `REROOT/Dev/Crew +1` / `-1` | 플레이 중 일꾼 수 조절(`CrewDirector`) |
| `CoopRunSync`·`WorldTreeSync` 컴포넌트 오른쪽 클릭 `Dev/...` | 판 상태 바꾸기·심기 연출 다시·세계수로 순간이동 |

## 새 기능을 붙이는 법

- **새 강화:** `Data/Upgrades/Coop/`(씨앗 강화는 `Seed/`)에 `UpgradeData`를 만들어 `UpgradeCatalog_02_Coop`에 넣고(같은 종류의 다음 단계는 앞 단계를 선행으로), `REROOT/Coop/Build Upgrade Panel`(씨앗 탭도 같이)로 창을 다시 만든 뒤 `REROOT/Validate Upgrade Tree`로 확인한다. 코드는 안 바꾼다.
- **새 스킬:** 휘두를 때 나가는 스킬은 `ISwingSkill`을 구현해 `CoopLifetimeScope`에 `.As<ISwingSkill>()`로 등록한다. 피해는 `ServerHitDealer`로, 연출은 `SkillEffects`에 RPC를 더해 그린다.
- **강화가 바꿀 새 수치:** `StatType` 맨 뒤에 값을 추가하고, 그 수치를 쓰는 곳에서 `IStatService.Evaluate`를 거치게 한다.
- **저장할 새 값:** `SaveData`에 속성을 추가하고, 그 값을 가진 클래스가 `ISaveable`을 구현해 Root에 등록한다. 기존 세이브와 안 맞으면 버전을 올리고 `Migrate`에 변환을 넣는다.
- **새 씬:** `SceneId`에 값을 추가하고 `SceneLoader`의 이름 표에 씬 이름을 넣은 뒤 Build Settings에 씬을 등록한다(지금: `TitleScene`(맨 앞), `CoopScene`. `ProjectSettings` 변경이라 따로 커밋). 씬마다 자기 LifetimeScope를 하나 두면 Root가 자동으로 부모가 된다.
- **새 공격 대상(바위 등):** `IDamageable`을 구현한다(휘두르기가 `ServerHitDealer.Deal`로 친다). 협동에서는 서버가 판정하므로 `NetworkForest`처럼 번호로 주고받는 동기화도 붙인다. 나무는 `IDamageable`이 아니라 숲 번호로 친다.
- **새 나무 종류:** 기존 나무 프리팹(`Prefabs/Trees/Tree_##_*`)을 복제해 `Visual` 아래 모델만 바꾸고, 그 나무가 들어갈 `TreeData`의 `Prefab`을 새 프리팹으로 바꾼다. 모델은 Blender에서 높이 1, 바닥 중앙 피벗, 7,000 삼각형, 1024 텍스처로 맞추고, 스케일을 메시에 굽게(`FBX_SCALE_ALL`) FBX로 내보낸다(아니면 유니티에서 100배 작게 들어온다). 체력·보상은 `TreeData`에만 있다. 특별한 반응이 필요할 때만 `Trees`를 상속해 `OnDamaged`/`FallAsync`를 재정의한다.
- **사운드:** `SoundId` 맨 뒤에 값을 추가하고(중간에 넣으면 `SoundLibrary`에 저장된 번호가 밀린다) `SoundLibrary` 에셋(`Data/Audio/`)에 파일을 연결한 뒤 `CoopSoundPresenter`에서 `IAudioService.PlaySfx`(화면 전체) 또는 `PlaySfxAt`(그 위치, 3D)을 부른다.
- **새 화면:** `UI/Views/`에 뷰 인터페이스를 만들고, 뷰는 표시와 클릭 알림만 한다. 프레젠터가 서비스와 잇고 씬 LifetimeScope에 `RegisterEntryPoint`로 등록한다.

## 등록 규칙

- 씬을 넘어 유지할 것: `RootLifetimeScope`. 그 씬에서만 쓸 것: 씬의 LifetimeScope.
- 씬 오브젝트·뷰: `RegisterComponent(...).AsImplementedInterfaces()`
- 시작 시 할 일이 있는 클래스: `RegisterEntryPoint<T>()` (`IInitializable`, `IStartable`). `ITickable`은 쓰지 않는다(코드 규칙의 Update 금지).
- 그 밖의 서비스: `Register<T>(Lifetime.Singleton).AsImplementedInterfaces()`
