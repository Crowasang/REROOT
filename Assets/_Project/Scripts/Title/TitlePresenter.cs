using System;
using R3;
using VContainer.Unity;

// 메인 화면을 잇는다. Play는 접속 창(Host·참가 코드, ConnectPresenter)을 열고,
// Settings는 설정 창을 열며(값 반영·닫기는 SettingsPresenter), Quit은 게임을 끈다.
public sealed class TitlePresenter : IStartable, IDisposable
{
    private readonly ITitleView _view;
    private readonly ISettingsView _settingsView;
    private readonly IConnectView _connectView;
    private readonly IApplicationQuitter _quitter;
    private readonly CompositeDisposable _disposables = new();

    public TitlePresenter(ITitleView _view, ISettingsView _settingsView, IConnectView _connectView, IApplicationQuitter _quitter)
    {
        this._view = _view;
        this._settingsView = _settingsView;
        this._connectView = _connectView;
        this._quitter = _quitter;
    }

    public void Start()
    {
        _view.OnCoopClicked.Subscribe(_ =>
        {
            _connectView.ShowMessage(string.Empty);
            _connectView.Show();
        }).AddTo(_disposables);
        _view.OnSettingsClicked.Subscribe(_ => _settingsView.Show()).AddTo(_disposables);
        _view.OnQuitClicked.Subscribe(_ => _quitter.Quit()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
