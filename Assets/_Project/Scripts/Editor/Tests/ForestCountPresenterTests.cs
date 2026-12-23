using NUnit.Framework;
using R3;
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
        // 한 프레임에 여러 그루가 쓰러져도 글자는 한 번만 바뀐다. 다음 프레임에 마지막 수가 보인다.
        FakeFrameProvider _frames = new();
        FrameProvider _original = ObservableSystem.DefaultFrameProvider;
        ObservableSystem.DefaultFrameProvider = _frames;
        FakeCoopRun _run = new();
        _run.TreesFelledValue.Value = 300;
        CoopSettings _settings = ScriptableObject.CreateInstance<CoopSettings>();
        FakeView _view = new();
        ForestCountPresenter _presenter = new(_view, _run, _settings);

        _presenter.Start();
        _frames.Advance(1);
        Assert.AreEqual((300, 1000000), (_view.Felled, _view.Total));

        _run.TreesFelledValue.Value = 301;
        _run.TreesFelledValue.Value = 302;
        _run.TreesFelledValue.Value = 303;
        Assert.AreEqual(300, _view.Felled);
        _frames.Advance(1);
        Assert.AreEqual(303, _view.Felled);

        // 몰아서 바뀐 뒤 한 그루만 쓰러져도 그 수가 그대로 남아야 한다(0으로 돌아가면 안 된다).
        _run.TreesFelledValue.Value = 304;
        _frames.Advance(3);
        Assert.AreEqual(304, _view.Felled);

        _presenter.Dispose();
        ObservableSystem.DefaultFrameProvider = _original;
        Object.DestroyImmediate(_settings);
    }
}
