using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// 앱 전체에서 하나만 사는 조립 담당. VContainerSettings에 등록돼 게임이 켜질 때 자동으로 만들어지고,
// 씬이 바뀌어도 유지된다. 모든 씬의 LifetimeScope가 이것을 부모로 삼아 여기 등록된 것을 받아 쓴다.
// 씬을 넘어 유지돼야 하는 것(재화, 강화, 기록, 저장, 씬 전환, 협동 접속)만 여기 둔다.
public class RootLifetimeScope : LifetimeScope
{
    [SerializeField] private UpgradeCatalog _upgradeCatalog;
    [SerializeField] private PrestigeSettings _prestigeSettings;
    [SerializeField] private LocalizationTable _localizationTable;

    [Header("협동 접속(메인 화면에서 접속하고 협동 씬까지 이어진다)")]
    [Tooltip("Prefabs/Core/NetworkManager(씬 관리 켬, 플레이어 자동 생성 끔)")]
    [SerializeField] private NetworkManager _networkManagerPrefab;
    [SerializeField] private CoopSettings _coopSettings;

    protected override void Configure(IContainerBuilder _builder)
    {
        // 비어 있으면 VContainer가 알아보기 어려운 오류를 내므로, 무엇을 하면 되는지 먼저 알린다.
        if (_networkManagerPrefab == null || _coopSettings == null)
        {
            throw new System.InvalidOperationException(
                "[RootLifetimeScope] 협동 접속 연결이 비어 있다(_networkManagerPrefab, _coopSettings). Prefabs/Core/NetworkManager와 CoopSettings를 넣는다.");
        }

        _builder.RegisterInstance(_upgradeCatalog);
        _builder.RegisterInstance(_prestigeSettings);
        _builder.RegisterInstance(_localizationTable);

        // 설정(저장 대상): 언어, 볼륨
        _builder.Register<LocalizationService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<SettingsService>(Lifetime.Singleton).AsImplementedInterfaces();

        // 진행 상태(저장 대상)
        _builder.Register<Wallet>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<PlayerRecords>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<UpgradeService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<PrestigeService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<StatService>(Lifetime.Singleton).AsImplementedInterfaces();

        // 저장·씬
        _builder.RegisterEntryPoint<SaveService>();
        _builder.RegisterEntryPoint<AutoSaveManager>();
        _builder.Register<SceneLoader>(Lifetime.Singleton).AsImplementedInterfaces();

        // 협동 접속: NetworkManager는 씬을 넘어 살아 있어야 참가자가 메인 화면에서 접속한 채 협동 씬으로 갈 수 있다.
        _builder.RegisterInstance(_coopSettings);
        _builder.RegisterComponentInNewPrefab(_networkManagerPrefab, Lifetime.Singleton).DontDestroyOnLoad();
        _builder.Register<RelayConnectionService>(Lifetime.Singleton).AsImplementedInterfaces();
        _builder.Register<NetworkCoopSceneSwitcher>(Lifetime.Singleton).As<ICoopSceneSwitcher>();
        _builder.RegisterEntryPoint<CoopSessionFlow>().As<ICoopSession>();
    }
}
