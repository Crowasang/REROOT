using System;
using R3;
using VContainer.Unity;

// 로딩 화면의 수명(Root). 접속되면 열고 끊기면 닫는다. 협동 씬이 준비되면 LoadingGate가 닫는다.
public sealed class LoadingScreenPresenter : IStartable, IDisposable
{
    private readonly ILoadingGate _gate;
    private readonly IConnectionService _connection;
    private readonly ILoadingScreenView _view;
    private readonly CompositeDisposable _disposables = new();

    public LoadingScreenPresenter(ILoadingGate _gate, IConnectionService _connection, ILoadingScreenView _view)
    {
        this._gate = _gate;
        this._connection = _connection;
        this._view = _view;
    }

    public void Start()
    {
        _connection.OnConnected.Subscribe(_ => _gate.Begin()).AddTo(_disposables);
        _connection.OnDisconnected.Subscribe(_ => _gate.Cancel()).AddTo(_disposables);
        _gate.IsVisible.Subscribe(_view.SetVisible).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
