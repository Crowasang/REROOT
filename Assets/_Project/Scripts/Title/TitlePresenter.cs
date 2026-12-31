using System;
using R3;
using VContainer.Unity;

// 메인 화면을 잇는다. Settings는 설정 창을 열고(값 반영·닫기는 SettingsPresenter), Credits는 만든 사람들 창을 열고 닫으며,
// Quit은 게임을 끈다. 이어하기·처음부터·참가하기는 ConnectPresenter가 맡는다.
public sealed class TitlePresenter : IStartable, IDisposable
{
    private readonly ITitleView _view;
    private readonly ISettingsView _settingsView;
    private readonly ITitleCreditsView _creditsView;
    private readonly IApplicationQuitter _quitter;
    private readonly CompositeDisposable _disposables = new();

    public TitlePresenter(ITitleView _view, ISettingsView _settingsView, ITitleCreditsView _creditsView, IApplicationQuitter _quitter)
    {
        this._view = _view;
        this._settingsView = _settingsView;
        this._creditsView = _creditsView;
        this._quitter = _quitter;
    }

    public void Start()
    {
        _creditsView.Hide();
        _view.OnSettingsClicked.Subscribe(_ => _settingsView.Show()).AddTo(_disposables);
        _view.OnCreditsClicked.Subscribe(_ => _creditsView.Show()).AddTo(_disposables);
        _creditsView.OnCloseClicked.Subscribe(_ => _creditsView.Hide()).AddTo(_disposables);
        _view.OnQuitClicked.Subscribe(_ => _quitter.Quit()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
