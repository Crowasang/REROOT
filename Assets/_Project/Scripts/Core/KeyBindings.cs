using System;
using System.Collections.Generic;
using System.Linq;
using R3;

// 바꾼 키(Root). 처음 값과 다른 것만 저장한다.
public sealed class KeyBindings : IKeyBindings, ISaveable, IDisposable
{
    // 메뉴를 여는 키라 다른 조작에 줄 수 없다.
    private const string MENU_PATH = "<Keyboard>/escape";

    private static readonly Dictionary<KeyAction, string> DEFAULTS = new()
    {
        [KeyAction.Forward] = "<Keyboard>/w",
        [KeyAction.Back] = "<Keyboard>/s",
        [KeyAction.Left] = "<Keyboard>/a",
        [KeyAction.Right] = "<Keyboard>/d",
        [KeyAction.Jump] = "<Keyboard>/space",
        [KeyAction.Chop] = "<Mouse>/leftButton",
        [KeyAction.Interact] = "<Keyboard>/e",
        [KeyAction.GiantAxe] = "<Mouse>/rightButton",
        [KeyAction.CleansingWave] = "<Keyboard>/r",
        [KeyAction.Upgrades] = "<Keyboard>/tab",
        [KeyAction.Map] = "<Keyboard>/m",
    };

    private readonly Dictionary<KeyAction, string> _paths = new(DEFAULTS);
    private readonly ReactiveProperty<int> _version = new(0);

    public ReadOnlyReactiveProperty<int> Version => _version;

    public string PathOf(KeyAction _action) => _paths[_action];

    public void Rebind(KeyAction _action, string _path)
    {
        if (!IsUsable(_path) || _paths[_action] == _path)
        {
            return;
        }

        foreach (KeyAction _other in DEFAULTS.Keys)
        {
            if (_other != _action && _paths[_other] == _path)
            {
                _paths[_other] = _paths[_action];
            }
        }

        _paths[_action] = _path;
        _version.Value++;
    }

    public void Reset()
    {
        foreach (KeyValuePair<KeyAction, string> _default in DEFAULTS)
        {
            _paths[_default.Key] = _default.Value;
        }

        _version.Value++;
    }

    public void Load(SaveData _data)
    {
        foreach (KeyAction _action in DEFAULTS.Keys)
        {
            _paths[_action] = _data.KeyBindings != null && _data.KeyBindings.TryGetValue(_action.ToString(), out string _path) && IsUsable(_path)
                ? _path
                : DEFAULTS[_action];
        }

        _version.Value++;
    }

    public void Write(SaveData _data)
    {
        _data.KeyBindings = _paths.Where(_pair => _pair.Value != DEFAULTS[_pair.Key]).ToDictionary(_pair => _pair.Key.ToString(), _pair => _pair.Value);
    }

    public void Dispose()
    {
        _version.Dispose();
    }

    private static bool IsUsable(string _path) => !string.IsNullOrEmpty(_path) && _path != MENU_PATH;
}
