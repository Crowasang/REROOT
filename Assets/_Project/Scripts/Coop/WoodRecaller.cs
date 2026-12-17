using System;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 서버 전용 목재 회수. 강화(RecallRatio)로 열리면 RecallInterval초마다 접속한 모든 사람의 가방에서
// 비율만큼 꺼내 분쇄기에 바로 넣는다(거리 상관없음). 빠질 때 그 사람 자리에서 분쇄기로 순간이동 연출을 보낸다.
// 서버 일이라 Netcode 틱에서 센다(서버가 시작된 뒤에만 씬이 열리므로 Start에서 바로 건다).
public sealed class WoodRecaller : IStartable, IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly IStatService _stats;
    private readonly IGrindZone _grindZone;
    private readonly CoopSettings _settings;
    private readonly SkillEffects _effects;
    private readonly ICrewRoster _crew;
    private readonly WoodRecall.Timer _timer = new();
    private NetworkTickSystem _tickSystem;

    public WoodRecaller(NetworkManager _networkManager, IStatService _stats, IGrindZone _grindZone, CoopSettings _settings, SkillEffects _effects, ICrewRoster _crew)
    {
        this._crew = _crew;
        this._networkManager = _networkManager;
        this._stats = _stats;
        this._grindZone = _grindZone;
        this._settings = _settings;
        this._effects = _effects;
    }

    public void Start()
    {
        if (_networkManager == null || !_networkManager.IsServer || _networkManager.NetworkTickSystem == null)
        {
            return;
        }

        _tickSystem = _networkManager.NetworkTickSystem;
        _tickSystem.Tick += HandleTick;
        _networkManager.OnServerStopped += HandleServerStopped;
    }

    public void Dispose()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }

        if (_networkManager != null)
        {
            _networkManager.OnServerStopped -= HandleServerStopped;
        }
    }

    private void HandleServerStopped(bool _wasHost)
    {
        Unsubscribe();
    }

    private void HandleTick()
    {
        if (!_networkManager.IsListening || _networkManager.ShutdownInProgress)
        {
            return;
        }

        float _ratio = _stats.Evaluate(StatType.RecallRatio, 0f);
        float _interval = _stats.Evaluate(StatType.RecallInterval, _settings.RecallIntervalSeconds);
        if (_timer.Tick(_networkManager.ServerTime.Time, _interval, _ratio > 0f))
        {
            RecallAll(_ratio);
        }
    }

    private void RecallAll(float _ratio)
    {
        foreach (NetworkClient _client in _networkManager.ConnectedClientsList)
        {
            if (_client.PlayerObject == null || !_client.PlayerObject.TryGetComponent(out PlayerBackpack _backpack) || !_backpack.IsSpawned)
            {
                continue;
            }

            int _amount = Mathf.Min(WoodRecall.TakeAmount(_backpack.Count.Value, _ratio), _grindZone.ServerFreeSpace);
            if (_amount <= 0)
            {
                continue;
            }

            int _taken = _backpack.ServerTake(_amount);
            int _added = _grindZone.ServerAdd(_taken);
            // 분쇄기가 다 못 받은 만큼은 가방에 돌려준다.
            if (_taken > _added)
            {
                _backpack.ServerAddAll(_taken - _added);
            }

            if (_added > 0)
            {
                _effects.PlayWarp(_client.PlayerObject.transform.position, _grindZone.DropPoint);
            }
        }

        RecallCrew(_ratio);
    }

    // 일꾼 가방도 같은 비율로 회수한다(일꾼은 뿌리 회수만 받는다).
    private void RecallCrew(float _ratio)
    {
        foreach (ICrewMember _member in _crew.Members)
        {
            int _amount = Mathf.Min(WoodRecall.TakeAmount(_member.WoodCount, _ratio), _grindZone.ServerFreeSpace);
            if (_amount <= 0)
            {
                continue;
            }

            int _taken = _member.ServerTake(_amount);
            int _added = _grindZone.ServerAdd(_taken);
            if (_taken > _added)
            {
                _member.ServerAddAll(_taken - _added);
            }

            if (_added > 0)
            {
                _effects.PlayWarp(_member.Position, _grindZone.DropPoint);
            }
        }
    }
}
