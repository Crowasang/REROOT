using System;
using R3;
using VContainer.Unity;

// 설정의 시야각을 내 플레이어의 1인칭 카메라에 넣는다(엔딩 연출 카메라는 건드리지 않는다).
public sealed class FieldOfViewPresenter : IStartable, IDisposable
{
    private readonly ILocalPlayer _localPlayer;
    private readonly ISettingsService _settings;
    private IDisposable _subscription;

    public FieldOfViewPresenter(ILocalPlayer _localPlayer, ISettingsService _settings)
    {
        this._localPlayer = _localPlayer;
        this._settings = _settings;
    }

    public void Start()
    {
        _subscription = _localPlayer.Player
            .CombineLatest(_settings.FieldOfView, (_player, _fov) => (_player, _fov))
            .Where(_value => _value._player != null)
            .Subscribe(_value => _value._player.SetFieldOfView(_value._fov));
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
