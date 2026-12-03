using System;
using R3;

// ILocalPlayer 구현. CoopPlayer가 내 것으로 스폰되면 Set, 디스폰되면 Clear를 부른다.
public sealed class LocalPlayerRegistry : ILocalPlayer, IDisposable
{
    private readonly ReactiveProperty<CoopPlayer> _player = new();

    public ReadOnlyReactiveProperty<CoopPlayer> Player => _player;

    public void Set(CoopPlayer _localPlayer)
    {
        _player.Value = _localPlayer;
    }

    /// <summary>지금 기록된 플레이어가 이 플레이어일 때만 비운다(늦게 온 다른 플레이어의 디스폰이 지우지 않게).</summary>
    public void Clear(CoopPlayer _localPlayer)
    {
        if (_player.Value == _localPlayer)
        {
            _player.Value = null;
        }
    }

    public void Dispose()
    {
        _player.Dispose();
    }
}
