using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// 협동 씬(CoopScene)의 조립 담당. 재화·수치·언어·저장은 부모인 RootLifetimeScope에서 받는다.
public class CoopLifetimeScope : LifetimeScope
{
    [Header("데이터")]
    [SerializeField] private CoopSettings _coopSettings;
    [Tooltip("플레이어 기본 능력치(이동 속도 등). 쿼터뷰와 같은 에셋을 쓴다.")]
    [SerializeField] private PlayerStatsData _playerStatsData;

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

    [Header("UI")]
    [SerializeField] private ConnectPanel _connectPanel;
    [SerializeField] private CoopHud _coopHud;
    [Tooltip("나가기 버튼. 내 플레이어가 있고 커서가 풀렸을 때만 보인다.")]
    [SerializeField] private LeavePanel _leavePanel;

    protected override void Configure(IContainerBuilder _builder)
    {
        // 데이터
        _builder.RegisterInstance(_coopSettings);
        _builder.RegisterInstance(_playerStatsData);

        // 네트워크
        _builder.RegisterComponent(_networkManager);
        _builder.Register<DirectIpConnectionService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.RegisterEntryPoint<CoopNetworkBootstrap>()
            .WithParameter("_prefabs", (IReadOnlyList<NetworkObject>)_injectedPrefabs)
            .WithParameter("_sceneObjects", (IReadOnlyList<NetworkObject>)_sceneNetworkObjects);
        _builder.RegisterComponent(_networkForest);
        _builder.RegisterComponent(_teamMoneySync).As<ITeamMoney>();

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

        // 흐름
        _builder.RegisterEntryPoint<ConnectPresenter>();
        _builder.RegisterEntryPoint<CoopHudPresenter>();
        _builder.RegisterEntryPoint<CoopCursorLock>().As<ICoopCursor>();
        _builder.RegisterEntryPoint<LeavePresenter>();
    }
}
