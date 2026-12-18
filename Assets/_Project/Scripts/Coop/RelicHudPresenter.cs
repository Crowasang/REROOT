using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 유물 찾기와 씨앗 HUD를 잇는다(모든 화면). 씨앗 칸은 씨앗이 있거나 유물을 하나라도 찾은 뒤부터 계속 보인다.
// 유물이 쓰러지면 가운데 알림과 씨앗 날아가기, 팀의 첫 유물이면 Tab 안내를 띄운다. 늦게 들어온 사람은 알림 없이 칸만 본다.
public sealed class RelicHudPresenter : IStartable, IDisposable
{
    // 날아가는 씨앗 아이콘 수(씨앗 수에 맞추되 너무 적거나 많지 않게)
    private const int MIN_FLY_ICONS = 3;
    private const int MAX_FLY_ICONS = 6;

    private readonly IRelicHudView _view;
    private readonly IRelics _relics;
    private readonly ITeamMoney _teamMoney;
    private readonly CompositeDisposable _disposables = new();
    private bool _isSlotShown;

    public RelicHudPresenter(IRelicHudView _view, IRelics _relics, ITeamMoney _teamMoney)
    {
        this._view = _view;
        this._relics = _relics;
        this._teamMoney = _teamMoney;
    }

    public void Start()
    {
        _teamMoney.Seeds.Subscribe(_ => RefreshSlot()).AddTo(_disposables);
        _relics.Found.Subscribe(_ => RefreshSlot()).AddTo(_disposables);
        _relics.OnFound.Subscribe(HandleFound).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void RefreshSlot()
    {
        int _seeds = _teamMoney.Seeds.CurrentValue;
        _isSlotShown |= _seeds > 0 || _relics.Found.CurrentValue > 0;
        _view.SetSeeds(_seeds, _isSlotShown);
    }

    private void HandleFound(RelicFound _found)
    {
        _isSlotShown = true;
        RefreshSlot();
        _view.ShowFound(_found.Seeds);
        _view.PlaySeedFly(Mathf.Clamp(_found.Seeds, MIN_FLY_ICONS, MAX_FLY_ICONS));
        if (_found.IsFirst)
        {
            _view.ShowFirstHint();
        }
    }
}
