using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// 씨앗 HUD: 씨앗 칸은 씨앗이 있거나 유물을 찾은 뒤부터 계속 보이고, 유물을 찾으면 가운데 알림·씨앗 날아가기, 첫 유물이면 Tab 안내.
public class RelicHudPresenterTests
{
    private sealed class FakeView : IRelicHudView
    {
        public (int seeds, bool visible)? Slot;
        public readonly List<int> Toasts = new();
        public readonly List<int> Flies = new();
        public int Hints;

        public void SetSeeds(int _seeds, bool _isVisible) => Slot = (_seeds, _isVisible);
        public void ShowFound(int _seeds) => Toasts.Add(_seeds);
        public void PlaySeedFly(int _icons) => Flies.Add(_icons);
        public void ShowFirstHint() => Hints++;
    }

    private sealed class FakeTeamMoney : ITeamMoney
    {
        public readonly ReactiveProperty<long> Value = new(0);
        public readonly ReactiveProperty<int> SeedValue = new(0);
        public ReadOnlyReactiveProperty<long> Money => Value;
        public ReadOnlyReactiveProperty<int> Seeds => SeedValue;
    }

    private FakeView _view;
    private FakeRelics _relics;
    private FakeTeamMoney _money;
    private RelicHudPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeView();
        _relics = new FakeRelics();
        _money = new FakeTeamMoney();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter?.Dispose();
    }

    private void Start()
    {
        _presenter = new RelicHudPresenter(_view, _relics, _money);
        _presenter.Start();
    }

    private void Find(int _seeds, bool _isFirst)
    {
        _relics.FoundValue.Value++;
        _relics.Found_.OnNext(new RelicFound(7, _seeds, Vector3.zero, _isFirst));
    }

    [Test]
    public void SeedSlot_HiddenUntilSeedsOrRelic_ThenAlwaysVisible()
    {
        Start();
        Assert.AreEqual((0, false), _view.Slot);

        _money.SeedValue.Value = 4;
        Assert.AreEqual((4, true), _view.Slot);

        // 씨앗을 다 써도 칸은 남는다(어디서 씨앗을 얻는지 계속 보이게).
        _money.SeedValue.Value = 0;
        Assert.AreEqual((0, true), _view.Slot);
    }

    [Test]
    public void OnFound_ShowsToastAndFly()
    {
        Start();

        Find(5, false);

        CollectionAssert.AreEqual(new[] { 5 }, _view.Toasts);
        Assert.AreEqual(1, _view.Flies.Count);
        Assert.IsTrue(_view.Slot.Value.visible);
    }

    [Test]
    public void OnFound_First_ShowsHint()
    {
        Start();

        Find(2, true);

        Assert.AreEqual(1, _view.Hints);
    }

    [Test]
    public void OnFound_NotFirst_NoHint()
    {
        Start();

        Find(3, false);

        Assert.AreEqual(0, _view.Hints);
    }

    [Test]
    public void LateJoin_WithSeeds_ShowsSlot_NoHint()
    {
        _money.SeedValue.Value = 9;
        _relics.FoundValue.Value = 3;

        Start();

        Assert.AreEqual((9, true), _view.Slot);
        Assert.AreEqual(0, _view.Hints);
        Assert.AreEqual(0, _view.Toasts.Count);
    }
}
