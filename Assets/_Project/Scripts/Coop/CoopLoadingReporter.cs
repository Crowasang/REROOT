using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 협동 씬이 준비됐다고 로딩 화면에 알린다(씬 entry point): 내 플레이어가 생기고, 숲이 서버와 맞춰지고, 내 둘레 나무가 다 보이면.
public sealed class CoopLoadingReporter : IStartable, IDisposable
{
    private readonly ILoadingReporter _reporter;
    private readonly ILocalPlayer _localPlayer;
    private readonly IForestSync _forestSync;
    private readonly INearTrees _nearTrees;
    private readonly CancellationTokenSource _cts = new();
    private readonly CompositeDisposable _disposables = new();

    public CoopLoadingReporter(ILoadingReporter _reporter, ILocalPlayer _localPlayer, IForestSync _forestSync, INearTrees _nearTrees)
    {
        this._reporter = _reporter;
        this._localPlayer = _localPlayer;
        this._forestSync = _forestSync;
        this._nearTrees = _nearTrees;
    }

    public void Start()
    {
        _localPlayer.Player.Where(_player => _player != null).Take(1)
            .Subscribe(_ => _reporter.ReportPlayerReady()).AddTo(_disposables);
        // 나무는 내 플레이어 둘레에서 꺼내므로 둘 다 온 뒤에 기다린다.
        _localPlayer.Player.CombineLatest(_forestSync.IsSynced, (_player, _isSynced) => _player != null && _isSynced)
            .Where(_isReady => _isReady).Take(1)
            .Subscribe(_ => ReportForestAsync(_cts.Token).Forget()).AddTo(_disposables);
    }

    private async UniTaskVoid ReportForestAsync(CancellationToken _token)
    {
        await _nearTrees.WaitShownAsync(_token);
        _reporter.ReportForestReady();
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _cts.Cancel();
        _cts.Dispose();
    }
}
