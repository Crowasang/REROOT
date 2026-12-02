using System;
using System.Collections.Generic;
using R3;

// 열린 스테이지 중 다음 세션에 들어갈 스테이지를 고른다.
// 해금은 따로 저장하지 않고 스테이지의 해금 강화를 샀는지로 정한다. 그래서 강화를 초기화(환생)하면 스테이지도 같이 닫힌다.
// 새 스테이지가 열리면(구매, 세이브 불러오기) 그 스테이지를 고른다. 고른 스테이지가 닫히면 열린 마지막 스테이지로 돌아간다.
public sealed class StageService : IStageService, IDisposable
{
    private readonly IUpgradeService _upgrades;
    private readonly StageCatalog _catalog;
    private readonly ReactiveProperty<StageData> _selected = new();
    private readonly List<StageData> _unlocked = new();
    private readonly HashSet<StageData> _previouslyUnlocked = new();
    private readonly IDisposable _subscription;

    public StageService(IUpgradeService _upgrades, StageCatalog _catalog)
    {
        this._upgrades = _upgrades;
        this._catalog = _catalog;
        Refresh();
        _subscription = _upgrades.OnLevelChanged.Subscribe(_ => Refresh());
    }

    public ReadOnlyReactiveProperty<StageData> Selected => _selected;
    public bool HasPrevious => SelectedIndex > 0;
    public bool HasNext => SelectedIndex >= 0 && SelectedIndex < _unlocked.Count - 1;

    private int SelectedIndex => _unlocked.IndexOf(_selected.Value);

    public void SelectPrevious()
    {
        if (HasPrevious)
        {
            _selected.Value = _unlocked[SelectedIndex - 1];
        }
    }

    public void SelectNext()
    {
        if (HasNext)
        {
            _selected.Value = _unlocked[SelectedIndex + 1];
        }
    }

    public void Dispose()
    {
        _subscription?.Dispose();
        _selected.Dispose();
    }

    public IReadOnlyList<StageData> Stages => _catalog.Stages;

    public void Select(StageData _stage)
    {
        if (_stage != null && _unlocked.Contains(_stage))
        {
            _selected.Value = _stage;
        }
    }

    public bool IsUnlocked(StageData _stage)
    {
        return _stage.UnlockUpgrade == null || _upgrades.GetLevel(_stage.UnlockUpgrade) > 0;
    }

    private void Refresh()
    {
        _unlocked.Clear();
        StageData _newest = null;
        foreach (StageData _stage in _catalog.Stages)
        {
            if (_stage == null || !IsUnlocked(_stage))
            {
                continue;
            }

            _unlocked.Add(_stage);
            if (!_previouslyUnlocked.Contains(_stage))
            {
                _newest = _stage;
            }
        }

        _previouslyUnlocked.Clear();
        _previouslyUnlocked.UnionWith(_unlocked);

        if (_newest != null)
        {
            _selected.Value = _newest;
        }
        else if (!_unlocked.Contains(_selected.Value))
        {
            _selected.Value = _unlocked.Count > 0 ? _unlocked[_unlocked.Count - 1] : null;
        }
    }
}
