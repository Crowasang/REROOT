using System;
using Unity.Netcode;
using VContainer.Unity;

// 정화의 물결(R) 칸과 내 플레이어의 그 스킬을 잇는다(씬 entry point). 카운트다운은 CooldownSlotBinding이 한다.
public sealed class CleansingWaveSlotPresenter : IStartable, IDisposable
{
    private readonly IWarpSlotView _view;
    private readonly ILocalPlayer _localPlayer;
    private readonly NetworkManager _networkManager;
    private readonly IKeyBindings _keys;
    private IDisposable _binding;

    public CleansingWaveSlotPresenter(IWarpSlotView _view, ILocalPlayer _localPlayer, NetworkManager _networkManager, IKeyBindings _keys)
    {
        this._view = _view;
        this._localPlayer = _localPlayer;
        this._networkManager = _networkManager;
        this._keys = _keys;
    }

    public void Start()
    {
        _binding = CooldownSlotBinding.Bind(_view, _localPlayer, _player => _player.CleansingWave, _networkManager, _keys, KeyAction.CleansingWave);
    }

    public void Dispose()
    {
        _binding?.Dispose();
    }
}
