using System;
using R3;
using VContainer.Unity;

// 이번 판에 벤 나무 수를 최종 목표(100만 그루) 대비로 HUD에 보여 준다.
// 벤 수는 호스트 세이브(ICoopRun.TreesFelled)라 플레이를 껐다 켜도 이어진다(처음부터를 누르면 0).
public sealed class ForestCountPresenter : IStartable, IDisposable
{
    private readonly ITreeCountView _view;
    private readonly ICoopRun _run;
    private readonly CoopSettings _settings;
    // 한 프레임에 수십 그루가 쓰러져도 글자는 한 번만 다시 쓴다.
    private IDisposable _subscription;

    public ForestCountPresenter(ITreeCountView _view, ICoopRun _run, CoopSettings _settings)
    {
        this._view = _view;
        this._run = _run;
        this._settings = _settings;
    }

    public void Start()
    {
        _subscription = _run.TreesFelled.ThrottleLastFrame(1).Subscribe(_felled => _view.SetTrees(_felled, _settings.TreeGoal));
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
