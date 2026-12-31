using NUnit.Framework;

// 키 바꾸기: 고른 키가 저장되고, 이미 쓰는 키를 고르면 서로 바꿔 어느 조작도 키를 잃지 않는다.
public class KeyBindingsTests
{
    [Test]
    public void Defaults_AreTheKeysTheGameHad()
    {
        KeyBindings _keys = new();

        Assert.AreEqual("<Keyboard>/w", _keys.PathOf(KeyAction.Forward));
        Assert.AreEqual("<Mouse>/leftButton", _keys.PathOf(KeyAction.Chop));
        Assert.AreEqual("<Keyboard>/tab", _keys.PathOf(KeyAction.Upgrades));
    }

    [Test]
    public void Rebind_ChangesTheKeyAndTellsListeners()
    {
        KeyBindings _keys = new();
        int _version = _keys.Version.CurrentValue;

        _keys.Rebind(KeyAction.Interact, "<Keyboard>/f");

        Assert.AreEqual("<Keyboard>/f", _keys.PathOf(KeyAction.Interact));
        Assert.AreNotEqual(_version, _keys.Version.CurrentValue);
    }

    [Test]
    public void Rebind_ToAUsedKey_SwapsTheTwo()
    {
        KeyBindings _keys = new();

        _keys.Rebind(KeyAction.Interact, "<Keyboard>/r");

        Assert.AreEqual("<Keyboard>/r", _keys.PathOf(KeyAction.Interact));
        Assert.AreEqual("<Keyboard>/e", _keys.PathOf(KeyAction.CleansingWave));
    }

    // ESC는 메뉴를 여는 키라 다른 조작에 주면 메뉴와 겹친다.
    [TestCase("<Keyboard>/escape")]
    [TestCase("")]
    [TestCase(null)]
    public void Rebind_IgnoresKeysThatCannotBeUsed(string _path)
    {
        KeyBindings _keys = new();

        _keys.Rebind(KeyAction.Map, _path);

        Assert.AreEqual("<Keyboard>/m", _keys.PathOf(KeyAction.Map));
    }

    [Test]
    public void ChangedKeys_SurviveSaveAndLoad()
    {
        KeyBindings _keys = new();
        _keys.Rebind(KeyAction.Interact, "<Keyboard>/r");
        SaveData _data = new();
        _keys.Write(_data);

        KeyBindings _next = new();
        _next.Load(_data);

        Assert.AreEqual("<Keyboard>/r", _next.PathOf(KeyAction.Interact));
        Assert.AreEqual("<Keyboard>/e", _next.PathOf(KeyAction.CleansingWave));
        Assert.AreEqual(2, _data.KeyBindings.Count, "바꾼 키만 저장한다");
    }

    // 다른 버전의 세이브: 모르는 조작이나 못 쓰는 키가 들어 있어도 처음 키로 켜진다.
    [Test]
    public void Load_SkipsUnknownEntries()
    {
        SaveData _data = new();
        _data.KeyBindings["Dance"] = "<Keyboard>/p";
        _data.KeyBindings["Warp"] = "<Keyboard>/q";
        _data.KeyBindings["Map"] = "<Keyboard>/escape";
        KeyBindings _keys = new();
        _keys.Rebind(KeyAction.Jump, "<Keyboard>/f");

        _keys.Load(_data);

        Assert.AreEqual("<Keyboard>/m", _keys.PathOf(KeyAction.Map));
        Assert.AreEqual("<Keyboard>/space", _keys.PathOf(KeyAction.Jump));
    }

    [Test]
    public void Reset_BringsEveryKeyBack()
    {
        KeyBindings _keys = new();
        _keys.Rebind(KeyAction.Chop, "<Keyboard>/f");

        _keys.Reset();

        Assert.AreEqual("<Mouse>/leftButton", _keys.PathOf(KeyAction.Chop));
    }

    [TestCase("<Keyboard>/w", "W")]
    [TestCase("<Keyboard>/tab", "Tab")]
    [TestCase("<Keyboard>/5", "5")]
    [TestCase("<Keyboard>/leftShift", "L Shift")]
    [TestCase("<Keyboard>/upArrow", "Up")]
    [TestCase("<Mouse>/leftButton", "LMB")]
    [TestCase("<Mouse>/rightButton", "RMB")]
    [TestCase("<Mouse>/forwardButton", "Mouse 5")]
    public void Label_IsShortEnoughForTheHud(string _path, string _expected)
    {
        Assert.AreEqual(_expected, KeyLabel.Of(_path));
    }

    [Test]
    public void MoveLabel_IsOneWordForLetters_AndSpacedForLongKeys()
    {
        KeyBindings _keys = new();
        Assert.AreEqual("WASD", KeyLabel.Move(_keys));

        _keys.Rebind(KeyAction.Forward, "<Keyboard>/upArrow");
        Assert.AreEqual("Up A S D", KeyLabel.Move(_keys));
    }
}
