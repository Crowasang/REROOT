using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// 협동 씬(CoopScene)의 조립 담당. 언어·설정·저장과 접속(NetworkManager, IConnectionService, CoopSettings)은 부모인 RootLifetimeScope에서 받는다.
// 메인 화면에서 접속한 뒤 호스트가 NGO 씬 관리로 이 씬을 열고, 참가자는 따라 연다.
// 팀 지갑·팀 강화·스탯은 쿼터뷰 세이브와 섞이지 않게 이 씬 전용 인스턴스(Wallet, UpgradeService, StatService)를 따로 둔다.
// 이 씬의 IWallet·IUpgradeService·IStatService·UpgradeCatalog는 모두 협동 것이다(Root 것을 가린다).
public class CoopLifetimeScope : LifetimeScope
{
    [Header("데이터")]
    [Tooltip("플레이어 기본 능력치(이동 속도 등). 쿼터뷰와 같은 에셋을 쓴다.")]
    [SerializeField] private PlayerStatsData _playerStatsData;
    [Tooltip("협동 팀 강화 목록(Tab 강화창). 쿼터뷰 카탈로그와 따로 둔다.")]
    [SerializeField] private UpgradeCatalog _upgradeCatalog;
    [Tooltip("100만 그루 숲 그리기 수치(근처 나무 반지름·보이는 거리·안개)")]
    [SerializeField] private ForestRenderSettings _forestRenderSettings;
    [Tooltip("숲 정화 수치(보라 오염 색·거리·정화 정도)")]
    [SerializeField] private PurifySettings _purifySettings;
    [SerializeField] private WorldTreeSettings _worldTreeSettings;
    [SerializeField] private RelicSettings _relicSettings;
    [Tooltip("숲 지도(M) 수치(Data/Coop/ForestMapSettings_01_Default)")]
    [SerializeField] private ForestMapSettings _forestMapSettings;
    [Tooltip("통나무 빨려 들어오기 수치(Data/Coop/LogPullSettings_01_Default)")]
    [SerializeField] private LogPullSettings _logPullSettings;
    [Tooltip("황금 통나무 수치(Data/Coop/GoldenLogSettings_01_Default)")]
    [SerializeField] private GoldenLogSettings _goldenLogSettings;
    [Tooltip("내가 벨 때의 손맛(멈칫·화면 튕김)")]
    [SerializeField] private HitFeelSettings _hitFeelSettings;
    [Tooltip("화면 글자 폰트. 로딩 때 글자를 미리 꺼내 둔다(FontWarmup).")]
    [SerializeField] private TMP_FontAsset _uiFont;

    [Header("네트워크")]
    [Tooltip("협동 플레이어 프리팹. 서버가 씬을 연 뒤 만든다(CoopPlayerSpawner). _injectedPrefabs와 NetworkManager 프리팹 목록에도 들어 있어야 한다.")]
    [SerializeField] private NetworkObject _playerPrefab;
    [Tooltip("컨테이너로 만들어 [Inject]를 넣을 네트워크 프리팹(플레이어, 목재 조각 등). NetworkManager의 프리팹 목록에도 들어 있어야 한다.")]
    [SerializeField] private List<NetworkObject> _injectedPrefabs = new();
    [Tooltip("바닥에 떨어지는 목재 조각 프리팹. _injectedPrefabs와 NetworkManager 프리팹 목록에도 들어 있어야 한다.")]
    [SerializeField] private NetworkObject _woodChunkPrefab;
    [Tooltip("일꾼 프리팹(REROOT/Coop/Build Crew Worker). 주입 프리팹 목록에도 넣는다.")]
    [SerializeField] private NetworkObject _crewWorkerPrefab;
    [SerializeField] private CrewSettings _crewSettings;
    [Tooltip("숲 seed를 나누는 씬 NetworkObject")]
    [SerializeField] private NetworkForest _networkForest;

    [Header("씬 오브젝트")]
    [SerializeField] private TreeSpawner _treeSpawner;
    [Tooltip("근처 너머 숲을 GPU 인스턴싱으로 그린다")]
    [SerializeField] private ForestInstanceRenderer _forestInstanceRenderer;
    [Tooltip("숲 바닥. 정화 셰이더로 숲과 같이 물든다(ForestPurifier).")]
    [SerializeField] private Renderer _floorRenderer;
    [Tooltip("숲 북쪽 너머의 세계수와 보라 안개(WorldTreePresenter가 세운다).")]
    [SerializeField] private WorldTreeView _worldTreeView;

    [Tooltip("세계수 베기(WorldTree의 NetworkObject). 숲을 다 벤 뒤 맞은 횟수를 세고 쓰러지면 엔딩.")]
    [SerializeField] private WorldTreeSync _worldTreeSync;
    [SerializeField] private CoopSpawnPoint _spawnPoint;
    [Tooltip("나무가 무너질 때 파티클을 재생한다")]
    [SerializeField] private TreeFellEffectPlayer _treeFellEffectPlayer;
    [Tooltip("접속 전에 화면을 비추는 카메라. 내 플레이어가 생기면 꺼진다.")]
    [SerializeField] private LobbyCamera _lobbyCamera;

    [Tooltip("가운데 분쇄기(씬 NetworkObject)")]
    [SerializeField] private GrinderMachine _grinderMachine;
    [Tooltip("팀 돈을 나누는 씬 NetworkObject")]
    [SerializeField] private TeamMoneySync _teamMoneySync;
    [Tooltip("판 흐름(베기·다 벴음·심기 연출·엔딩)을 나누는 씬 NetworkObject")]
    [SerializeField] private CoopRunSync _coopRunSync;
    [Tooltip("엔딩 크레딧 건너뛰기 표를 모으는 씬 NetworkObject")]
    [SerializeField] private CreditsSkipSync _creditsSkipSync;
    [Tooltip("팀 튜토리얼 진행을 세고 나누는 씬 NetworkObject")]
    [SerializeField] private TutorialSync _tutorialSync;
    [SerializeField] private TutorialSettings _tutorialSettings;
    [Tooltip("팀 강화 레벨을 나누고 구매 요청을 받는 씬 NetworkObject")]
    [SerializeField] private TeamUpgradeSync _teamUpgradeSync;
    [Tooltip("스킬 연출(번개, 길을 여는 도끼, 정화의 물결)을 모든 화면에 그리는 씬 NetworkObject")]
    [SerializeField] private SkillEffects _skillEffects;
    [Tooltip("정화의 물결(R) 수치")]
    [SerializeField] private CleansingWaveSettings _cleansingWaveSettings;
    [Tooltip("정화의 물결 초록 고리(SkillEffects 아래)")]
    [SerializeField] private CleansingWaveRingView _cleansingWaveRing;
    [Tooltip("길을 여는 도끼(우클릭) 수치")]
    [SerializeField] private GiantAxeSettings _giantAxeSettings;
    [Tooltip("길을 여는 도끼 연출(SkillEffects 아래)")]
    [SerializeField] private GiantAxeView _giantAxeView;
    [Tooltip("굴러가는 통나무 수치(Data/Coop/RollingLogSettings_01_Default)")]
    [SerializeField] private RollingLogSettings _rollingLogSettings;
    [Tooltip("굴러가는 통나무 연출(SkillEffects 아래)")]
    [SerializeField] private RollingLogView _rollingLogView;
    [Tooltip("도끼 단계별 손에 드는 모델")]
    [SerializeField] private AxeSkinSettings _axeSkinSettings;
    [Tooltip("운반 드론 프리팹. _injectedPrefabs와 NetworkManager 프리팹 목록에도 들어 있어야 한다.")]

    [Header("UI")]
    [SerializeField] private CoopHud _coopHud;
    [Tooltip("정화의 물결(R) 칸. REROOT/Coop/Build Cleansing Wave Slot이 만들고 연결한다.")]
    [SerializeField] private WarpSlotView _cleansingWaveSlotView;
    [Tooltip("길을 여는 도끼(우클릭) 칸. REROOT/Coop/Build Giant Axe Slot이 만들고 연결한다.")]
    [SerializeField] private WarpSlotView _giantAxeSlotView;
    [Tooltip("골드 옆 씨앗 칸·유물 발견 알림(메뉴 REROOT/Coop/Build Relic Hud)")]
    [SerializeField] private RelicHudView _relicHudView;
    [Tooltip("화면 위 가운데 퀘스트 칸: 키 그림 + 할 일(메뉴 REROOT/Coop/Build Quest Bar)")]
    [SerializeField] private QuestBarView _questBarView;
    [Tooltip("나가기 버튼. 내 플레이어가 있고 커서가 풀렸을 때만 보인다.")]
    [SerializeField] private LeavePanel _leavePanel;
    [Tooltip("Tab으로 여는 팀 강화창")]
    [SerializeField] private CoopUpgradePanel _upgradePanel;
    [Tooltip("숲 지도 창(M). REROOT/Coop/Build Forest Map이 만들고 연결한다.")]
    [SerializeField] private ForestMapPanel _forestMapPanel;
    [Tooltip("100만 그루를 다 베면 모두에게 보이는 엔딩 창(메뉴 REROOT/Coop/Build Ending Panel)")]
    [SerializeField] private EndingPanel _endingPanel;
    [Tooltip("엔딩 연출 뒤에 올라가는 크레딧 화면(메뉴 REROOT/Coop/Build Credits Panel)")]
    [SerializeField] private CreditsView _creditsView;
    [Tooltip("엔딩 심기 연출 숫자(시간표, 서는 자리, 카메라)")]
    [SerializeField] private EndingSettings _endingSettings;
    [Tooltip("엔딩 심기 연출 물체(연출 카메라, 씨앗, 싹, 분쇄기 기준)")]
    [SerializeField] private EndingCinematicView _endingCinematicView;
    [Tooltip("HUD 캔버스 맨 위의 검은 판(엔딩 암전)")]
    [SerializeField] private ScreenFadeView _screenFade;
    [Tooltip("ESC 메뉴의 Settings로 여는 설정 창(메인 화면과 같은 SettingsPanel 프리팹)")]
    [SerializeField] private SettingsPanel _settingsPanel;

    protected override void Configure(IContainerBuilder _builder)
    {
        // 팀 강화 연결이 빠지면 VContainer가 알아보기 어려운 NullReference를 내므로, 무엇을 하면 되는지 먼저 알린다.
        if (_playerPrefab == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] _playerPrefab이 비어 있다. CoopPlayer 프리팹을 넣는다.");
        }

        if (_upgradeCatalog == null || _teamUpgradeSync == null || _upgradePanel == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 팀 강화 연결이 비어 있다(_upgradeCatalog, _teamUpgradeSync, _upgradePanel). " +
                "CoopScene을 연 채로 메뉴 REROOT/Coop/Build Upgrade Panel을 실행하고 씬을 저장한다.");
        }

        if (_coopRunSync == null || _relicSettings == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 판 흐름 연결이 비어 있다(_coopRunSync, _relicSettings). " +
                "CoopScene의 CoopRunSync 오브젝트와 Data/Coop/RelicSettings_01_Default를 넣는다.");
        }

        if (_forestMapSettings == null || _forestMapPanel == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 숲 지도 연결이 비어 있다(_forestMapSettings, _forestMapPanel). " +
                "Data/Coop/ForestMapSettings_01_Default를 넣고, CoopScene을 연 채로 메뉴 REROOT/Coop/Build Forest Map을 실행한다.");
        }

        if (_logPullSettings == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] _logPullSettings가 비어 있다. Data/Coop/LogPullSettings_01_Default를 넣는다.");
        }

        if (_goldenLogSettings == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] _goldenLogSettings가 비어 있다. Data/Coop/GoldenLogSettings_01_Default를 넣는다.");
        }

        if (_hitFeelSettings == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] _hitFeelSettings가 비어 있다. Data/Coop/HitFeelSettings_01_Default를 넣는다.");
        }

        if (_endingPanel == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 엔딩 창 연결이 비어 있다(_endingPanel). " +
                "CoopScene을 연 채로 메뉴 REROOT/Coop/Build Ending Panel을 실행하고 씬을 저장한다.");
        }

        if (_creditsSkipSync == null || _creditsView == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 크레딧 연결이 비어 있다(_creditsSkipSync, _creditsView). " +
                "CoopScene을 연 채로 메뉴 REROOT/Coop/Build Credits Panel을 실행하고 씬을 저장한다.");
        }

        if (_skillEffects == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 스킬 연결이 비어 있다(_skillEffects). " +
                "CoopScene의 SkillEffects 오브젝트를 넣는다.");
        }

        if (_cleansingWaveSettings == null || _cleansingWaveRing == null || _cleansingWaveSlotView == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 정화의 물결 연결이 비어 있다(_cleansingWaveSettings, _cleansingWaveRing, _cleansingWaveSlotView). " +
                "Data/Coop/CleansingWaveSettings_01_Default와 SkillEffects 아래 고리를 넣고, 메뉴 REROOT/Coop/Build Cleansing Wave Slot을 실행한다.");
        }

        if (_rollingLogSettings == null || _rollingLogView == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 굴러가는 통나무 연결이 비어 있다(_rollingLogSettings, _rollingLogView). " +
                "Data/Coop/RollingLogSettings_01_Default와 SkillEffects 아래 RollingLog를 넣는다.");
        }

        if (_giantAxeSettings == null || _giantAxeView == null || _giantAxeSlotView == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 길을 여는 도끼 연결이 비어 있다(_giantAxeSettings, _giantAxeView, _giantAxeSlotView). " +
                "Data/Coop/GiantAxeSettings_01_Default와 SkillEffects 아래 GiantAxe를 넣고, 메뉴 REROOT/Coop/Build Giant Axe Slot을 실행한다.");
        }

        // 데이터
        _builder.RegisterInstance(_playerStatsData);
        _builder.RegisterInstance(_forestRenderSettings);
        _builder.RegisterInstance(_purifySettings);
        _builder.RegisterInstance(_worldTreeSettings);
        _builder.RegisterInstance(_relicSettings);
        _builder.RegisterInstance(_forestMapSettings);
        _builder.RegisterInstance(_logPullSettings);
        _builder.RegisterInstance(_goldenLogSettings);
        _builder.RegisterInstance(_hitFeelSettings);
        _builder.RegisterInstance(_cleansingWaveSettings);
        _builder.RegisterInstance(_giantAxeSettings);
        _builder.RegisterInstance(_upgradeCatalog);

        // 팀 지갑·팀 강화·스탯(협동 씬 전용 인스턴스. ISaveable로 등록하지 않고, 호스트 세이브는 CoopWorldSaver가 모아 ICoopWorldStore에 넣는다)
        _builder.Register<Wallet>(Lifetime.Singleton).As<IWallet>().AsSelf();
        _builder.Register<UpgradeService>(Lifetime.Singleton).As<IUpgradeService>().AsSelf();
        _builder.Register<StatService>(Lifetime.Singleton).As<IStatService>();

        // 네트워크(NetworkManager·접속 서비스는 Root)
        _builder.Register<CoopNetworkBootstrap>(Lifetime.Singleton)
            .WithParameter("_prefabs", (IReadOnlyList<NetworkObject>)_injectedPrefabs);
        // 참가자는 씬을 불러오자마자 다른 사람의 플레이어를 받으므로 Start를 기다리지 않고 바로 핸들러를 건다.
        _builder.RegisterBuildCallback(_container => _container.Resolve<CoopNetworkBootstrap>().AddHandlers());
        _builder.RegisterEntryPoint<CoopSceneGuard>();
        _builder.RegisterEntryPoint<CoopPlayerSpawner>().WithParameter(_playerPrefab);
        _builder.RegisterComponent(_networkForest).AsSelf().As<IForestSync>();
        _builder.RegisterComponent(_teamMoneySync).As<ITeamMoney>();
        _builder.RegisterComponent(_teamUpgradeSync).As<ITeamUpgrades>();
        _builder.RegisterComponent(_coopRunSync).As<ICoopRun>().AsSelf();
        _builder.RegisterComponent(_creditsSkipSync).As<ICreditsSkip>();
        _builder.RegisterComponent(_tutorialSync).As<ITutorial>();
        _builder.RegisterInstance(_tutorialSettings);

        // 타격·스킬(서버에서만 돈다. 휘두르기 판정 뒤 FirstPersonAttack이 ISwingSkill 목록을 차례로 부른다)
        _builder.Register<ServerHitDealer>(Lifetime.Singleton);
        // 나무별 마지막에 친 사람(쓰러지면 그 사람 가방에 목재를 넣는다: ServerHitDealer가 적고 WoodChunkSpawner가 꺼낸다)
        _builder.Register<TreeFellerLedger>(Lifetime.Singleton);
        // 서버 일꾼 명단·나무 예약
        _builder.Register<CrewRoster>(Lifetime.Singleton).As<ICrewRoster>();
        _builder.RegisterInstance(_crewSettings);
        _builder.Register<CrewTreeFinder>(Lifetime.Singleton);
        _builder.Register<CrewSearchTurn>(Lifetime.Singleton);
        _builder.RegisterEntryPoint<CrewDirector>().WithParameter(_crewWorkerPrefab);
        _builder.Register<SplinterSkill>(Lifetime.Singleton).As<ISwingSkill>();
        _builder.Register<LightningSkill>(Lifetime.Singleton).As<ISwingSkill>();
        _builder.Register<GoldenLogSkill>(Lifetime.Singleton).As<ISwingSkill>();
        _builder.RegisterInstance(_rollingLogSettings);
        _builder.Register<RollingLogSkill>(Lifetime.Singleton).As<ISwingSkill>();
        _builder.RegisterComponent(_rollingLogView).AsSelf().As<IRollingLogs>();
        _builder.RegisterBuildCallback(_container => _container.Resolve<RollingLogView>());
        _builder.RegisterComponent(_skillEffects).AsSelf().As<IEffectWarmup>().As<IGoldenLogs>();
        _builder.RegisterComponent(_cleansingWaveRing).AsSelf().As<ICleansingWaveCasts>();
        _builder.RegisterBuildCallback(_container => _container.Resolve<CleansingWaveRingView>());

        // 손에 든 도끼 모양(강화 레벨은 모든 컴퓨터에 동기화되므로 각자 계산한다)
        _builder.RegisterInstance(_axeSkinSettings);
        _builder.Register<AxeTierSource>(Lifetime.Singleton).As<IAxeTier>();
        _builder.RegisterComponent(_giantAxeView).AsSelf().As<IGiantAxeImpacts>();
        _builder.RegisterBuildCallback(_container => _container.Resolve<GiantAxeView>());

        // 목재
        _builder.RegisterEntryPoint<WoodChunkSpawner>().WithParameter(_woodChunkPrefab).As<IWoodChunkSpawner>();

        // 분쇄기
        _builder.RegisterComponent(_grinderMachine).As<IGrindZone>();

        // 플레이어
        _builder.Register<LocalPlayerRegistry>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();

        // 씬 오브젝트
        // 숲은 번호로 도는 데이터(Forest), 모습은 ForestInstanceRenderer, 둘레의 길 막는 콜라이더는 TreeSpawner가 맡는다.
        _builder.Register<Forest>(Lifetime.Singleton).As<IForest>().AsSelf();
        _builder.Register<RelicTracker>(Lifetime.Singleton).As<IRelics>();
        _builder.RegisterEntryPoint<RelicSeedRewarder>();
        // 숲 재질의 정화 복제본. 가까운 나무·먼 나무·바닥이 같은 복제본을 쓴다.
        _builder.Register<PurifyMaterials>(Lifetime.Singleton);
        _builder.Register<ForestModels>(Lifetime.Singleton);
        _builder.RegisterComponent(_treeSpawner).AsSelf();
        _builder.RegisterComponent(_forestInstanceRenderer).AsSelf().As<INearTrees>();
        _builder.RegisterComponent(_spawnPoint).AsImplementedInterfaces();
        _builder.RegisterComponent(_lobbyCamera);
        _builder.RegisterComponent(_treeFellEffectPlayer).AsSelf().As<IEffectWarmup>();
        // 아무도 가져다 쓰지 않으므로 컨테이너가 만들어지면 바로 꺼내 [Inject]가 실행되게 한다.
        _builder.RegisterBuildCallback(_container => _container.Resolve<TreeFellEffectPlayer>());
        _builder.RegisterBuildCallback(_container => _container.Resolve<ForestInstanceRenderer>());
        // 벤 비율·판 상태로 숲·바닥·안개 정화 값을 갱신한다.
        _builder.RegisterEntryPoint<ForestPurifier>().WithParameter(_floorRenderer).AsSelf();
        // 숲 북쪽 너머에 세계수를 세우고 정화 색·안개를 입힌다.
        _builder.RegisterEntryPoint<WorldTreePresenter>().WithParameter(_worldTreeView);
        // 칠 때 뻗는 금·떨어지는 잎, 다 치면 쓰러지는 장면.
        _builder.Register<WorldTreeEffects>(Lifetime.Singleton).As<IWorldTreeEffects, IEffectWarmup>();
        _builder.RegisterEntryPoint<WorldTreeDamagePresenter>();
        _builder.Register<WorldTreeFallScene>(Lifetime.Singleton);
        // 숲을 다 베기 전에 세계수 안개 경계에 다가가면 남은 나무 알림.
        _builder.RegisterEntryPoint<WorldTreeGatePresenter>().WithParameter(_worldTreeView);
        _builder.RegisterEntryPoint<WorldTreeZoneWatcher>().WithParameter(_worldTreeView);
        _builder.RegisterComponent(_worldTreeSync).AsSelf().As<IWorldTreeHits>();
        _builder.RegisterInstance(_worldTreeView);
        _builder.RegisterInstance(_endingSettings);
        _builder.RegisterInstance(_endingCinematicView);
        _builder.RegisterBuildCallback(_container => _endingCinematicView.BindGroundAxe(_container.Resolve<IAxeTier>(), _axeSkinSettings));

        // 뷰
        _builder.RegisterComponent(_coopHud).As<ICoopHudView>().As<ITreeCountView>();
        _builder.RegisterComponent(_relicHudView).As<IRelicHudView>();
        _builder.RegisterComponent(_questBarView).As<IQuestBarView>();
        _builder.RegisterComponent(_leavePanel).As<ILeaveView>();
        _builder.RegisterComponent(_upgradePanel).As<ICoopUpgradeView>();
        _builder.RegisterComponent(_endingPanel).As<IEndingView>();
        _builder.RegisterComponent(_creditsView).As<ICreditsView>();
        _builder.RegisterComponent(_screenFade).As<IScreenFadeView>();
        _builder.RegisterComponent(_settingsPanel).As<ISettingsView>();
        _builder.RegisterComponent(_settingsPanel.KeyPanel).As<IKeyBindingView>();

        // 흐름
        _builder.RegisterEntryPoint<CoopHudPresenter>();
        // 스킬 칸 뷰는 형식이 같아서 발표자마다 자기 칸을 따로 넘긴다.
        _builder.RegisterEntryPoint<CleansingWaveSlotPresenter>().WithParameter<IWarpSlotView>(_cleansingWaveSlotView);
        _builder.RegisterEntryPoint<GiantAxeSlotPresenter>().WithParameter<IWarpSlotView>(_giantAxeSlotView);
        _builder.RegisterEntryPoint<QuestPresenter>();
        _builder.RegisterEntryPoint<ForestCountPresenter>();
        _builder.Register<ForestMapPainter>(Lifetime.Singleton);
        _builder.RegisterComponent(_forestMapPanel).As<IForestMapView>();
        _builder.RegisterEntryPoint<ForestMapPresenter>().As<IEffectWarmup>();
        _builder.RegisterEntryPoint<LogPullPresenter>();
        _builder.Register<FontWarmup>(Lifetime.Singleton).As<IEffectWarmup>().WithParameter(_uiFont);
        _builder.RegisterEntryPoint<HitFeelPresenter>();
        _builder.RegisterEntryPoint<FieldOfViewPresenter>();
        _builder.RegisterEntryPoint<BrightnessPresenter>();
        // 맞은 나무 번쩍임·흔들림(맞은 시각만 적고 셰이더가 그린다)
        _builder.RegisterEntryPoint<TreeHitReactor>();
        _builder.RegisterEntryPoint<CoopCursorLock>().As<ICoopCursor>();
        _builder.RegisterEntryPoint<LeavePresenter>();
        _builder.RegisterEntryPoint<SettingsPresenter>();
        _builder.RegisterEntryPoint<KeyBindingPresenter>();
        _builder.RegisterEntryPoint<CoopSoundPresenter>();
        _builder.RegisterEntryPoint<CoopUpgradePresenter>().As<IEffectWarmup>();
        _builder.RegisterEntryPoint<RelicHudPresenter>();
        _builder.RegisterEntryPoint<EndingPresenter>();
        // 세계수가 쓰러지면 씨앗 심기 연출(끝나면 호스트가 판을 끝내 엔딩 창이 열린다)
        _builder.RegisterEntryPoint<EndingCinematicPresenter>();
        // 연출 끝의 크레딧(모두 ESC를 누르면 건너뛰기)
        _builder.RegisterEntryPoint<CreditsPresenter>().As<ICreditsRoll, IEffectWarmup>();

        // 호스트 세이브(호스트만: 자동 저장 시점, 저장 값은 Root의 ICoopWorldStore)
        _builder.RegisterEntryPoint<CoopWorldSaver>();
        _builder.RegisterEntryPoint<CoopLoadingReporter>();
    }
}
