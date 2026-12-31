using System;
using R3;
using VContainer.Unity;

// 키 설정 화면을 IKeyBindings와 잇는다. 설정 창의 키 바꾸기 버튼으로 열고, 지금 키를 그리며, 누른 키를 반영한다(저장은 AutoSaveManager).
public sealed class KeyBindingPresenter : IStartable, IDisposable
{
    private readonly IKeyBindingView _view;
    private readonly ISettingsView _settingsView;
    private readonly IKeyBindings _keys;
    private readonly CompositeDisposable _disposables = new();

    public KeyBindingPresenter(IKeyBindingView _view, ISettingsView _settingsView, IKeyBindings _keys)
    {
        this._view = _view;
        this._settingsView = _settingsView;
        this._keys = _keys;
    }

    public void Start()
    {
        _view.Hide();
        _keys.Version.Subscribe(_ => Draw()).AddTo(_disposables);
        _settingsView.OnKeysClicked.Subscribe(_ => _view.Show()).AddTo(_disposables);
        _view.OnBackClicked.Subscribe(_ => _view.Hide()).AddTo(_disposables);
        _view.OnActionClicked.Subscribe(_view.Listen).AddTo(_disposables);
        _view.OnKeyPicked.Subscribe(_picked => _keys.Rebind(_picked.Action, _picked.Path)).AddTo(_disposables);
        _view.OnResetClicked.Subscribe(_ => _keys.Reset()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void Draw()
    {
        foreach (KeyAction _action in Enum.GetValues(typeof(KeyAction)))
        {
            _view.SetKey(_action, KeyLabel.Of(_keys, _action));
        }
    }
}
