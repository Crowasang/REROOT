using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// 앱 전체에서 하나만 사는 조립 담당. VContainerSettings에 등록돼 게임이 켜질 때 자동으로 만들어지고,
// 씬이 바뀌어도 유지된다. 모든 씬의 LifetimeScope가 이것을 부모로 삼아 여기 등록된 것을 받아 쓴다.
// 씬을 넘어 유지돼야 하는 것(설정·언어와 저장, 씬 전환, 협동 접속)만 여기 둔다.
public class RootLifetimeScope : LifetimeScope
{
    [SerializeField] private LocalizationTable _localizationTable;

    [Tooltip("Data/Audio/SoundLibrary_01_Default")]
    [SerializeField] private SoundLibrary _soundLibrary;

    [Header("협동 접속(메인 화면에서 접속하고 협동 씬까지 이어진다)")]
    [Tooltip("Prefabs/Core/NetworkManager(씬 관리 켬, 플레이어 자동 생성 끔)")]
    [SerializeField] private NetworkManager _networkManagerPrefab;
    [SerializeField] private CoopSettings _coopSettings;

    [Header("로딩 화면(접속되면 열리고 협동 씬이 준비되면 닫힌다)")]
    [Tooltip("Prefabs/UI/LoadingScreen(REROOT/Build Loading Screen)")]
    [SerializeField] private LoadingScreenView _loadingScreenPrefab;

    protected override void Configure(IContainerBuilder _builder)
    {
        // 비어 있으면 VContainer가 알아보기 어려운 오류를 내므로, 무엇을 하면 되는지 먼저 알린다.
        if (_networkManagerPrefab == null || _coopSettings == null || _loadingScreenPrefab == null)
        {
            throw new System.InvalidOperationException(
                "[RootLifetimeScope] 협동 접속 연결이 비어 있다(_networkManagerPrefab, _coopSettings, _loadingScreenPrefab). Prefabs/Core/NetworkManager, CoopSettings, Prefabs/UI/LoadingScreen을 넣는다.");
        }

        _builder.RegisterInstance(_localizationTable);

        // 설정(저장 대상): 언어, 볼륨, 프레임 제한, 그래픽 품질, 마우스 감도·시야각, 바꾼 키 등
        _builder.Register<LocalizationService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<SettingsService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<KeyBindings>(Lifetime.Singleton).AsImplementedInterfaces();

        // 소리: 씬을 넘어 유지되고, 볼륨은 설정에서 받는다. 무엇을 틀지는 씬의 소리 담당(CoopSoundPresenter)이 정한다.
        _builder.RegisterInstance(_soundLibrary);
        _builder.RegisterComponentOnNewGameObject<AudioPlayer>(Lifetime.Singleton, "AudioPlayer").DontDestroyOnLoad().AsImplementedInterfaces();
        _builder.RegisterEntryPoint<AudioSettingsBinder>();

        // 프레임 제한: 제한이 없으면 메뉴에서도 CPU·GPU를 다 쓴다. 창이 뒤로 가면 더 낮춘다.
        _builder.RegisterEntryPoint<FrameRateLimiter>();
        // 그래픽 품질(해상도 비율·그림자)
        _builder.RegisterEntryPoint<GraphicsQualityApplier>();
        // 전체 화면·창 모드
        _builder.RegisterEntryPoint<DisplayModeApplier>();
        // 작업 스레드가 기다리며 헛도는 CPU 줄이기
        _builder.RegisterEntryPoint<WorkerThreadLimiter>();
        // 처음 휘두를 때 끊기지 않게 게임 코드를 미리 컴파일
        _builder.RegisterEntryPoint<JitWarmup>();

        // 켤 때 한 번 보이는 번쩍임 경고를 봤는지(메인 화면으로 돌아와도 기억한다)
        _builder.Register<LaunchNotice>(Lifetime.Singleton).As<ILaunchNotice>();

        // 저장·씬(협동 세계 기록 = 호스트 세이브, 언제 저장할지는 협동 씬의 CoopWorldSaver)
        _builder.Register<LearnedControls>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<CoopWorldStore>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.RegisterEntryPoint<SaveService>();
        _builder.RegisterEntryPoint<AutoSaveManager>();
        _builder.Register<SceneLoader>(Lifetime.Singleton).AsImplementedInterfaces();

        // 협동 접속: NetworkManager는 씬을 넘어 살아 있어야 참가자가 메인 화면에서 접속한 채 협동 씬으로 갈 수 있다.
        _builder.RegisterInstance(_coopSettings);
        _builder.RegisterComponentInNewPrefab(_networkManagerPrefab, Lifetime.Singleton).DontDestroyOnLoad();
        _builder.Register<RelayConnectionService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<NetworkCoopSceneSwitcher>(Lifetime.Singleton).As<ICoopSceneSwitcher>();
        _builder.RegisterEntryPoint<CoopSessionFlow>().As<ICoopSession>();

        // 로딩 화면: 씬이 바뀌어도 살아 있어야 메인 화면에서 협동 씬까지 이어 보인다.
        _builder.Register<LoadingGate>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.RegisterComponentInNewPrefab(_loadingScreenPrefab, Lifetime.Singleton).DontDestroyOnLoad().As<ILoadingScreenView>();
        _builder.RegisterEntryPoint<LoadingScreenPresenter>();
    }
}
