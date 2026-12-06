using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// 협동 씬(CoopScene)의 조립 담당. 언어·설정·저장은 부모인 RootLifetimeScope에서 받는다.
// 팀 지갑·팀 강화·스탯은 쿼터뷰 세이브와 섞이지 않게 이 씬 전용 인스턴스(Wallet, UpgradeService, StatService)를 따로 둔다.
// 이 씬의 IWallet·IUpgradeService·IStatService·UpgradeCatalog는 모두 협동 것이다(Root 것을 가린다).
public class CoopLifetimeScope : LifetimeScope
{
    [Header("데이터")]
    [SerializeField] private CoopSettings _coopSettings;
    [Tooltip("플레이어 기본 능력치(이동 속도 등). 쿼터뷰와 같은 에셋을 쓴다.")]
    [SerializeField] private PlayerStatsData _playerStatsData;
    [Tooltip("협동 팀 강화 목록(Tab 강화창). 쿼터뷰 카탈로그와 따로 둔다.")]
    [SerializeField] private UpgradeCatalog _upgradeCatalog;

    [Header("네트워크")]
    [SerializeField] private NetworkManager _networkManager;
    [Tooltip("컨테이너로 만들어 [Inject]를 넣을 네트워크 프리팹(플레이어, 목재 조각 등). NetworkManager의 프리팹 목록에도 들어 있어야 한다.")]
    [SerializeField] private List<NetworkObject> _injectedPrefabs = new();
    [Tooltip("씬에 놓인 네트워크 오브젝트(숲, 팀 돈, 분쇄기). 참가자가 지우지 않고 그대로 쓰도록 핸들러를 건다. 새로 놓으면 여기에도 넣는다.")]
    [SerializeField] private List<NetworkObject> _sceneNetworkObjects = new();
    [Tooltip("바닥에 떨어지는 목재 조각 프리팹. _injectedPrefabs와 NetworkManager 프리팹 목록에도 들어 있어야 한다.")]
    [SerializeField] private NetworkObject _woodChunkPrefab;
    [Tooltip("숲 seed를 나누는 씬 NetworkObject")]
    [SerializeField] private NetworkForest _networkForest;

    [Header("씬 오브젝트")]
    [SerializeField] private TreeSpawner _treeSpawner;
    [SerializeField] private CoopSpawnPoint _spawnPoint;
    [Tooltip("나무가 무너질 때 파티클을 재생한다")]
    [SerializeField] private TreeFellEffectPlayer _treeFellEffectPlayer;
    [Tooltip("접속 전에 화면을 비추는 카메라. 내 플레이어가 생기면 꺼진다.")]
    [SerializeField] private LobbyCamera _lobbyCamera;

    [Tooltip("가운데 분쇄기(씬 NetworkObject)")]
    [SerializeField] private GrinderMachine _grinderMachine;
    [Tooltip("팀 돈을 나누는 씬 NetworkObject")]
    [SerializeField] private TeamMoneySync _teamMoneySync;
    [Tooltip("팀 강화 레벨을 나누고 구매 요청을 받는 씬 NetworkObject")]
    [SerializeField] private TeamUpgradeSync _teamUpgradeSync;

    [Header("UI")]
    [SerializeField] private ConnectPanel _connectPanel;
    [SerializeField] private CoopHud _coopHud;
    [Tooltip("나가기 버튼. 내 플레이어가 있고 커서가 풀렸을 때만 보인다.")]
    [SerializeField] private LeavePanel _leavePanel;
    [Tooltip("Tab으로 여는 팀 강화창")]
    [SerializeField] private CoopUpgradePanel _upgradePanel;

    protected override void Configure(IContainerBuilder _builder)
    {
        // 팀 강화 연결이 빠지면 VContainer가 알아보기 어려운 NullReference를 내므로, 무엇을 하면 되는지 먼저 알린다.
        if (_upgradeCatalog == null || _teamUpgradeSync == null || _upgradePanel == null)
        {
            throw new System.InvalidOperationException(
                "[CoopLifetimeScope] 팀 강화 연결이 비어 있다(_upgradeCatalog, _teamUpgradeSync, _upgradePanel). " +
                "CoopScene을 연 채로 메뉴 REROOT/Coop/Build Upgrade Panel을 실행하고 씬을 저장한다.");
        }

        // 데이터
        _builder.RegisterInstance(_coopSettings);
        _builder.RegisterInstance(_playerStatsData);
        _builder.RegisterInstance(_upgradeCatalog);

        // 팀 지갑·팀 강화·스탯(협동 씬 전용 인스턴스. ISaveable로 등록하지 않으므로 쿼터뷰 세이브에 들어가지 않는다)
        _builder.Register<Wallet>(Lifetime.Singleton).As<IWallet>().AsSelf();
        _builder.Register<UpgradeService>(Lifetime.Singleton).As<IUpgradeService>().AsSelf();
        _builder.Register<StatService>(Lifetime.Singleton).As<IStatService>();

        // 네트워크
        _builder.RegisterComponent(_networkManager);
        _builder.Register<DirectIpConnectionService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.RegisterEntryPoint<CoopNetworkBootstrap>()
            .WithParameter("_prefabs", (IReadOnlyList<NetworkObject>)_injectedPrefabs)
            .WithParameter("_sceneObjects", (IReadOnlyList<NetworkObject>)_sceneNetworkObjects);
        _builder.RegisterComponent(_networkForest);
        _builder.RegisterComponent(_teamMoneySync).As<ITeamMoney>();
        _builder.RegisterComponent(_teamUpgradeSync).As<ITeamUpgrades>();

        // 목재
        _builder.RegisterEntryPoint<WoodChunkSpawner>().WithParameter(_woodChunkPrefab).As<IWoodChunkSpawner>();

        // 분쇄기
        _builder.RegisterComponent(_grinderMachine).As<IGrindZone>();

        // 플레이어
        _builder.Register<LocalPlayerRegistry>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();

        // 씬 오브젝트
        _builder.RegisterComponent(_treeSpawner).AsImplementedInterfaces();
        _builder.RegisterComponent(_spawnPoint).AsImplementedInterfaces();
        _builder.RegisterComponent(_lobbyCamera);
        _builder.RegisterComponent(_treeFellEffectPlayer);
        // 아무도 가져다 쓰지 않으므로 컨테이너가 만들어지면 바로 꺼내 [Inject]가 실행되게 한다.
        _builder.RegisterBuildCallback(_container => _container.Resolve<TreeFellEffectPlayer>());

        // 뷰
        _builder.RegisterComponent(_connectPanel).AsImplementedInterfaces();
        _builder.RegisterComponent(_coopHud).As<ICoopHudView>();
        _builder.RegisterComponent(_leavePanel).As<ILeaveView>();
        _builder.RegisterComponent(_upgradePanel).As<ICoopUpgradeView>();

        // 흐름
        _builder.RegisterEntryPoint<ConnectPresenter>();
        _builder.RegisterEntryPoint<CoopHudPresenter>();
        _builder.RegisterEntryPoint<CoopCursorLock>().As<ICoopCursor>();
        _builder.RegisterEntryPoint<LeavePresenter>();
        _builder.RegisterEntryPoint<CoopUpgradePresenter>();
    }
}
