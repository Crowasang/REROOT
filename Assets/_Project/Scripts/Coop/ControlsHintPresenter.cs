using System;
using R3;
using VContainer.Unity;

// 내 로딩이 끝나면(LoadingGate가 닫히면) 화면 아래 조작키 안내를 한 번 띄운다.
// 이미 닫혀 있으면 바로 띄운다. 같은 씬에서 다시 로딩해도 또 띄우지 않는다.
public sealed class ControlsHintPresenter : IStartable, IDisposable
{
    private readonly ILoadingGate _gate;
    private readonly IControlsHintView _view;
    private IDisposable _subscription;

    public ControlsHintPresenter(ILoadingGate _gate, IControlsHintView _view)
    {
        this._gate = _gate;
        this._view = _view;
    }

    public void Start()
    {
        _subscription = _gate.IsVisible
            .Where(_isVisible => !_isVisible)
            .Take(1)
            .Subscribe(_ => _view.Show());
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
