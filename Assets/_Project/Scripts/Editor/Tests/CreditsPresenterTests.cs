using NUnit.Framework;
using R3;
using UnityEngine;

// 크레딧 창은 글자가 많아 처음 켤 때 끊긴다. 로딩 화면 뒤에서 한 번 켰다가 열리기 전에 끈다.
public class CreditsPresenterTests
{
    private FakeView _view;
    private EndingSettings _settings;
    private CreditsPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeView();
        _settings = ScriptableObject.CreateInstance<EndingSettings>();
        _presenter = new CreditsPresenter(_view, new FakeCoopRun(), null, null, new FakeCursor(), new FakeSkip(), _settings);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        Object.DestroyImmediate(_settings);
    }

    [Test]
    public void Warm_DrawsCreditsOnScreen()
    {
        Warmup.Warm(Vector3.zero, Vector3.forward);

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual(0.5f, _view.Scroll, 0.01f);
    }

    [Test]
    public void EndWarm_HidesCredits()
    {
        Warmup.Warm(Vector3.zero, Vector3.forward);

        Warmup.EndWarm();

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void Warm_IsNotRolling()
    {
        Warmup.Warm(Vector3.zero, Vector3.forward);

        Assert.IsFalse(_presenter.IsRolling.CurrentValue, "크레딧 음악·ESC 막기가 켜지면 안 된다");
    }

    private IEffectWarmup Warmup
    {
        get
        {
            Assert.IsInstanceOf<IEffectWarmup>(_presenter);
            return (IEffectWarmup)(object)_presenter;
        }
    }

    private sealed class FakeView : ICreditsView
    {
        public bool IsShown { get; private set; }
        public float Scroll { get; private set; }

        public void Show() => IsShown = true;
        public void Hide() => IsShown = false;
        public void SetScroll(float _progress) => Scroll = _progress;
        public void SetSkipCount(int _votes, int _players) { }
    }

    private sealed class FakeSkip : ICreditsSkip
    {
        public ReadOnlyReactiveProperty<int> Votes { get; } = new ReactiveProperty<int>(0);
        public ReadOnlyReactiveProperty<int> Players { get; } = new ReactiveProperty<int>(1);
        public bool IsAllVoted => false;
        public void RequestSkip() { }
        public void ServerReset() { }
    }

    private sealed class FakeCursor : ICoopCursor
    {
        public ReadOnlyReactiveProperty<bool> IsLocked { get; } = new ReactiveProperty<bool>(true);
        public ReadOnlyReactiveProperty<bool> IsMenuOpen { get; } = new ReactiveProperty<bool>(false);
        public ReadOnlyReactiveProperty<bool> AreWindowsBlocked { get; } = new ReactiveProperty<bool>(false);
        public Observable<Unit> OnBlockedEscape => Observable.Empty<Unit>();
        public void CloseMenu() { }
        public void OpenWindow() { }
        public void OpenFixedWindow() { }
        public void CloseWindow(bool _relock) { }
        public void SetMenuBlocked(bool _isBlocked) { }
        public void SetWindowsBlocked(bool _isBlocked) { }
    }
}
