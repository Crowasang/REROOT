using NUnit.Framework;
using UnityEngine;

// 협동 HUD 나무 수: 이번 판에 벤 나무(호스트 세이브에 남아 다시 켜도 이어진다)와 최종 목표(100만, CoopSettings)로 남은 수를 그리고, 10%마다 알린다.
public class ForestCountPresenterTests
{
    private sealed class FakeView : ITreeCountView
    {
        public int Felled = -1;
        public int Total = -1;
        public int Notice = -1;

        public void SetTrees(int _felled, int _total)
        {
            Felled = _felled;
            Total = _total;
        }

        public void ShowClearedNotice(int _percent)
        {
            Notice = _percent;
        }
    }

    private FakeCoopRun _run;
    private CoopSettings _settings;
    private ForestMapSettings _mapSettings;
    private FakeView _view;
    private ForestCountPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _run = new FakeCoopRun();
        _run.TreesFelledValue.Value = 300;
        _settings = ScriptableObject.CreateInstance<CoopSettings>();
        _mapSettings = ScriptableObject.CreateInstance<ForestMapSettings>();
        _view = new FakeView();
        _presenter = new ForestCountPresenter(_view, _run, _settings, _mapSettings);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        Object.DestroyImmediate(_settings);
        Object.DestroyImmediate(_mapSettings);
    }

    [Test]
    public void Start_ShowsFelledOverGoal_AndFollowsFelledCount()
    {
        Assert.AreEqual((300, 1000000), (_view.Felled, _view.Total));

        _run.TreesFelledValue.Value = 301;
        Assert.AreEqual(301, _view.Felled);
    }

    [Test]
    public void Start_NoNotice()
    {
        Assert.AreEqual(-1, _view.Notice);
    }

    [Test]
    public void CrossTenPercent_ShowsNotice()
    {
        _run.TreesFelledValue.Value = 100000;

        Assert.AreEqual(10, _view.Notice);
    }
}
