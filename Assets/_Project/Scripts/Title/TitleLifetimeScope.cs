using UnityEngine;
using VContainer;
using VContainer.Unity;

// 메인 화면 씬(TitleScene)의 조립 담당. 씬 전환·설정·언어·협동 접속은 부모인 RootLifetimeScope에서 받는다.
public class TitleLifetimeScope : LifetimeScope
{
    [SerializeField] private TitlePanel _titlePanel;
    [SerializeField] private SettingsPanel _settingsPanel;
    [Tooltip("만든 사람들 창. 메뉴 REROOT/Build Title Scene이 만든다.")]
    [SerializeField] private TitleCreditsPanel _creditsPanel;
    [Tooltip("참가 코드·접속 안내·처음부터 확인 창. 메뉴 REROOT/Build Title Scene이 만든다.")]
    [SerializeField] private ConnectPanel _connectPanel;
    [Tooltip("켤 때 한 번 뜨는 번쩍임 경고. 메뉴 REROOT/Build Photosensitivity Warning이 만든다.")]
    [SerializeField] private PhotosensitivityPanel _photosensitivityPanel;

    protected override void Configure(IContainerBuilder _builder)
    {
        _builder.RegisterComponent(_titlePanel).As<ITitleView>();
        _builder.RegisterComponent(_settingsPanel).As<ISettingsView>();
        _builder.RegisterComponent(_settingsPanel.KeyPanel).As<IKeyBindingView>();
        _builder.RegisterComponent(_creditsPanel).As<ITitleCreditsView>();
        _builder.RegisterComponent(_connectPanel).As<IConnectView>();
        _builder.RegisterComponent(_photosensitivityPanel).As<IPhotosensitivityView>();
        _builder.Register<ApplicationQuitter>(Lifetime.Singleton).As<IApplicationQuitter>();
        _builder.RegisterEntryPoint<TitlePresenter>();
        _builder.RegisterEntryPoint<SettingsPresenter>();
        _builder.RegisterEntryPoint<KeyBindingPresenter>();
        _builder.RegisterEntryPoint<ConnectPresenter>();
        _builder.RegisterEntryPoint<PhotosensitivityPresenter>();
        _builder.RegisterEntryPoint<TitleSoundPresenter>();
    }
}
