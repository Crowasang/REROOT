using System;
using R3;
using VContainer.Unity;

// 협동 씬이 준비됐다고 로딩 화면에 알린다(씬 entry point): 내 플레이어가 생기고, 숲이 서버와 맞춰지면.
public sealed class CoopLoadingReporter : IStartable, IDisposable
{
    private readonly ILoadingReporter _reporter;
    private readonly ILocalPlayer _localPlayer;
    private readonly IForestSync _forestSync;
    private readonly CompositeDisposable _disposables = new();

    public CoopLoadingReporter(ILoadingReporter _reporter, ILocalPlayer _localPlayer, IForestSync _forestSync)
    {
        this._reporter = _reporter;
        this._localPlayer = _localPlayer;
        this._forestSync = _forestSync;
    }

    public void Start()
    {
        _localPlayer.Player.Where(_player => _player != null).Take(1)
            .Subscribe(_ => _reporter.ReportPlayerReady()).AddTo(_disposables);
        _forestSync.IsSynced.Where(_isSynced => _isSynced).Take(1)
            .Subscribe(_ => _reporter.ReportForestReady()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
