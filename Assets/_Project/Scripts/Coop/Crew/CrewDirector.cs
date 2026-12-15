using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 서버 전용. 일꾼 수(CrewCount 스탯)와 판 상태에 맞춰 일꾼을 스폰/디스폰한다.
// 벨 때(Playing)와 숲을 다 벤 뒤(Cleared)만 있고, 연출·엔딩·REROOT 화면에서는 0명이다(CrewMath.ActiveCount).
public sealed class CrewDirector : IStartable, IDisposable
{
#if UNITY_EDITOR
    // 개발용(에디터 전용). REROOT/Dev/Crew +1 메뉴가 올린다. 빌드에는 들어가지 않는다.
    public static int DevExtraCrew;
    public static event Action DevChanged;

    public static void DevAddCrew(int _amount)
    {
        DevExtraCrew = Mathf.Max(0, DevExtraCrew + _amount);
        DevChanged?.Invoke();
    }
#endif

    private readonly NetworkManager _networkManager;
    private readonly IStatService _stats;
    private readonly ICoopRun _run;
    private readonly CrewSettings _settings;
    private readonly IGrindZone _grindZone;
    private readonly NetworkObject _crewPrefab;
    private readonly List<CrewWorker> _workers = new();
    private readonly CompositeDisposable _disposables = new();

    public CrewDirector(NetworkManager _networkManager, IStatService _stats, ICoopRun _run, CrewSettings _settings, IGrindZone _grindZone, NetworkObject _crewPrefab)
    {
        this._networkManager = _networkManager;
        this._stats = _stats;
        this._run = _run;
        this._settings = _settings;
        this._grindZone = _grindZone;
        this._crewPrefab = _crewPrefab;
#if UNITY_EDITOR
        // 플레이를 새로 시작하면 개발용 일꾼 수는 0부터.
        DevExtraCrew = 0;
#endif
    }

    public void Start()
    {
        if (_networkManager == null || !_networkManager.IsServer)
        {
            return;
        }

        _stats.OnChanged.Subscribe(_ => Refresh()).AddTo(_disposables);
        _run.State.Subscribe(_ => Refresh()).AddTo(_disposables);
        _networkManager.OnServerStopped += HandleServerStopped;
#if UNITY_EDITOR
        DevChanged += Refresh;
#endif
        Refresh();
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_networkManager != null)
        {
            _networkManager.OnServerStopped -= HandleServerStopped;
        }
#if UNITY_EDITOR
        DevChanged -= Refresh;
#endif
    }

    private void HandleServerStopped(bool _wasHost)
    {
        _workers.Clear();
    }

    private void Refresh()
    {
        if (_networkManager == null || !_networkManager.IsServer || !_networkManager.IsListening || _networkManager.ShutdownInProgress)
        {
            return;
        }

        float _count = _stats.Evaluate(StatType.CrewCount, 0f);
#if UNITY_EDITOR
        _count += DevExtraCrew;
#endif
        int _target = CrewMath.ActiveCount(_run.State.CurrentValue, _count, _settings.MaxCrew);
        _workers.RemoveAll(_worker => _worker == null || !_worker.IsSpawned);
        while (_workers.Count < _target)
        {
            Spawn(_workers.Count);
        }

        while (_workers.Count > _target)
        {
            CrewWorker _last = _workers[^1];
            _workers.RemoveAt(_workers.Count - 1);
            if (_last != null && _last.IsSpawned)
            {
                _last.NetworkObject.Despawn(true);
            }
        }
    }

    // 분쇄기 둘레 자기 자리에서 시작한다(위치는 저장하지 않는다).
    private void Spawn(int _slot)
    {
        Vector3 _center = _grindZone.DropPoint;
        int _count = Mathf.Max(1, _settings.MaxCrew);
        float _angle = (_slot + 0.5f) / _count * Mathf.PI * 2f;
        Vector3 _position = new Vector3(_center.x + Mathf.Cos(_angle) * _settings.GrinderStandRadius, 0f, _center.z + Mathf.Sin(_angle) * _settings.GrinderStandRadius);
        Quaternion _rotation = Quaternion.LookRotation(new Vector3(_position.x - _center.x, 0f, _position.z - _center.z).normalized + Vector3.forward * 0.0001f);
        NetworkObject _spawned = _crewPrefab.InstantiateAndSpawn(_networkManager, NetworkManager.ServerClientId, true, false, false, _position, _rotation);
        if (_spawned == null || !_spawned.TryGetComponent(out CrewWorker _worker))
        {
            return;
        }

        _worker.ServerInit(_slot);
        _workers.Add(_worker);
    }
}
