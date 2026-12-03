using NUnit.Framework;
using UnityEngine;

// 내 플레이어 기록: 내 플레이어가 생기면 값이 들어가고, 그 플레이어가 사라질 때만 비운다.
public class LocalPlayerRegistryTests
{
    private GameObject _first;
    private GameObject _second;

    [SetUp]
    public void SetUp()
    {
        _first = new GameObject("First");
        _second = new GameObject("Second");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_first);
        Object.DestroyImmediate(_second);
    }

    [Test]
    public void Set_PublishesPlayer()
    {
        var _registry = new LocalPlayerRegistry();
        CoopPlayer _player = _first.AddComponent<CoopPlayer>();
        _registry.Set(_player);
        Assert.AreSame(_player, _registry.Player.CurrentValue);
    }

    [Test]
    public void Clear_OtherPlayer_KeepsCurrent()
    {
        var _registry = new LocalPlayerRegistry();
        CoopPlayer _player = _first.AddComponent<CoopPlayer>();
        _registry.Set(_player);
        _registry.Clear(_second.AddComponent<CoopPlayer>());
        Assert.AreSame(_player, _registry.Player.CurrentValue);
    }

    [Test]
    public void Clear_SamePlayer_Empties()
    {
        var _registry = new LocalPlayerRegistry();
        CoopPlayer _player = _first.AddComponent<CoopPlayer>();
        _registry.Set(_player);
        _registry.Clear(_player);
        Assert.IsNull(_registry.Player.CurrentValue);
    }
}
