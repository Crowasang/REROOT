using System;
using R3;

// 로딩 화면을 보일지 정한다(순수, Root). 접속되면 열고, 내 플레이어와 숲이 둘 다 준비되면 닫는다.
// 열지 않았을 때 온 준비 알림(REROOT로 숲을 다시 받을 때 등)은 화면을 열지 않는다.
public sealed class LoadingGate : ILoadingGate, ILoadingReporter, IDisposable
{
    private readonly ReactiveProperty<bool> _isVisible = new(false);
    private bool _isPlayerReady;
    private bool _isForestReady;

    public ReadOnlyReactiveProperty<bool> IsVisible => _isVisible;

    public void Begin()
    {
        _isPlayerReady = false;
        _isForestReady = false;
        _isVisible.Value = true;
    }

    public void Cancel()
    {
        _isVisible.Value = false;
    }

    public void ReportPlayerReady()
    {
        _isPlayerReady = true;
        HideIfReady();
    }

    public void ReportForestReady()
    {
        _isForestReady = true;
        HideIfReady();
    }

    public void Dispose()
    {
        _isVisible.Dispose();
    }

    private void HideIfReady()
    {
        if (_isPlayerReady && _isForestReady)
        {
            _isVisible.Value = false;
        }
    }
}
