using NUnit.Framework;
using UnityEngine;

// 협동 HUD 나무 수: 이번 판에 벤 나무(호스트 세이브에 남아 다시 켜도 이어진다) / 최종 목표(100만, CoopSettings).
public class ForestCountPresenterTests
{
    private sealed class FakeView : ITreeCountView
    {
        public int Felled = -1;
        public int Total = -1;

        public void SetTrees(int _felled, int _total)
        {
            Felled = _felled;
            Total = _total;
        }
    }

    [Test]
    public void Start_ShowsFelledOverGoal_AndFollowsFelledCount()
    {
        FakeCoopRun _run = new();
        _run.TreesFelledValue.Value = 300;
        CoopSettings _settings = ScriptableObject.CreateInstance<CoopSettings>();
        FakeView _view = new();
        ForestCountPresenter _presenter = new(_view, _run, _settings);

        _presenter.Start();
        Assert.AreEqual((300, 1000000), (_view.Felled, _view.Total));

        _run.TreesFelledValue.Value = 301;
        Assert.AreEqual(301, _view.Felled);

        _presenter.Dispose();
        Object.DestroyImmediate(_settings);
    }
}
