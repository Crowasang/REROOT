using System.Collections.Generic;
using NUnit.Framework;
using R3;

// 키 설정 화면: 설정 창의 버튼으로 열리고, 고른 키를 반영해 다시 그린다.
public class KeyBindingPresenterTests
{
    private sealed class FakeKeyView : IKeyBindingView
    {
        public readonly Subject<KeyAction> Actions = new();
        public readonly Subject<(KeyAction, string)> Picks = new();
        public readonly Subject<Unit> Resets = new();
        public readonly Subject<Unit> Backs = new();
        public readonly Dictionary<KeyAction, string> Labels = new();
        public KeyAction? Listening;
        public bool IsShown = true;

        public Observable<KeyAction> OnActionClicked => Actions;
        public Observable<(KeyAction Action, string Path)> OnKeyPicked => Picks;
        public Observable<Unit> OnResetClicked => Resets;
        public Observable<Unit> OnBackClicked => Backs;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;

        public void Listen(KeyAction _action) => Listening = _action;

        public void SetKey(KeyAction _action, string _label) => Labels[_action] = _label;
    }

    private FakeKeyView _view;
    private FakeSettingsView _settingsView;
    private KeyBindings _keys;
    private KeyBindingPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeKeyView();
        _settingsView = new FakeSettingsView();
        _keys = new KeyBindings();
        _presenter = new KeyBindingPresenter(_view, _settingsView, _keys);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _keys.Dispose();
    }

    [Test]
    public void OpensFromSettings_AndGoesBack()
    {
        Assert.IsFalse(_view.IsShown);

        _settingsView.Keys.OnNext(Unit.Default);
        Assert.IsTrue(_view.IsShown);

        _view.Backs.OnNext(Unit.Default);
        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void PickedKey_IsAppliedAndDrawn()
    {
        Assert.AreEqual("E", _view.Labels[KeyAction.Interact]);

        _view.Actions.OnNext(KeyAction.Interact);
        Assert.AreEqual(KeyAction.Interact, _view.Listening);

        _view.Picks.OnNext((KeyAction.Interact, "<Keyboard>/r"));
        Assert.AreEqual("R", _view.Labels[KeyAction.Interact]);
        Assert.AreEqual("E", _view.Labels[KeyAction.CleansingWave]);

        _view.Resets.OnNext(Unit.Default);
        Assert.AreEqual("E", _view.Labels[KeyAction.Interact]);
    }
}
