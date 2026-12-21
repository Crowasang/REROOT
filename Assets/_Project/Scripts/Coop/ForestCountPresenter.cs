using System;
using R3;
using VContainer.Unity;

// 이번 판에 남은 나무 수(최종 목표 100만 그루 - 벤 수)를 HUD에 크게 보여 주고, 10%씩 벨 때마다 가운데에 알린다(ForestMilestones).
// 벤 수는 호스트 세이브(ICoopRun.TreesFelled)라 플레이를 껐다 켜도 이어진다(처음부터를 누르면 0).
public sealed class ForestCountPresenter : IStartable, IDisposable
{
    private readonly ITreeCountView _view;
    private readonly ICoopRun _run;
    private readonly CoopSettings _settings;
    private readonly ForestMilestones _milestones;
    private IDisposable _subscription;

    public ForestCountPresenter(ITreeCountView _view, ICoopRun _run, CoopSettings _settings, ForestMapSettings _mapSettings)
    {
        _milestones = new ForestMilestones(_mapSettings.MilestoneStepPercent);
        this._view = _view;
        this._run = _run;
        this._settings = _settings;
    }

    public void Start()
    {
        _subscription = _run.TreesFelled.Subscribe(_felled =>
        {
            _view.SetTrees(_felled, _settings.TreeGoal);
            int? _percent = _milestones.Observe(_felled, _settings.TreeGoal);
            if (_percent.HasValue)
            {
                _view.ShowClearedNotice(_percent.Value);
            }
        });
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
