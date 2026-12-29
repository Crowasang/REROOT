using System;
using R3;
using Unity.Netcode;
using VContainer.Unity;

// 서버 전용: CheckSeconds마다 접속한 플레이어가 (숲을 다 벤 뒤) 세계수 구역 안인지 보고 CoopPlayer에 알린다(구역 안 = 기본 공격 속도·이동 속도, 스킬 없음).
public sealed class WorldTreeZoneWatcher : IStartable, IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly WorldTreeSettings _settings;
    private readonly WorldTreeView _view;
    private readonly ICoopRun _run;
    private IDisposable _subscription;

    public WorldTreeZoneWatcher(NetworkManager _networkManager, WorldTreeSettings _settings, WorldTreeView _view, ICoopRun _run)
    {
        this._networkManager = _networkManager;
        this._settings = _settings;
        this._view = _view;
        this._run = _run;
    }

    public void Start()
    {
        if (_networkManager == null || !_networkManager.IsServer || _view == null)
        {
            return;
        }

        _subscription = Observable.Interval(TimeSpan.FromSeconds(_settings.CheckSeconds)).Subscribe(_ => Check());
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }

    private void Check()
    {
        if (!_networkManager.IsListening || _networkManager.ShutdownInProgress)
        {
            return;
        }

        foreach (NetworkClient _client in _networkManager.ConnectedClientsList)
        {
            if (_client.PlayerObject == null || !_client.PlayerObject.TryGetComponent(out CoopPlayer _player) || !_player.IsSpawned)
            {
                continue;
            }

            _player.ServerSetPlainZone(WorldTreeZone.IsPlain(_player.transform.position, _view.Position, _settings.MistRadius, _run.State.CurrentValue));
        }
    }
}
