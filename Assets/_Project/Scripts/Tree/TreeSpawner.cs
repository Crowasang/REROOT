using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer;

// 내 둘레에서 길을 막는 나무 담당. 숲(IForest)은 번호로만 돌아가고 모습은 ForestInstanceRenderer가 모두 그린다.
// 이 컴포넌트는 보는 위치 둘레(ColliderRadius)의 서 있는 나무에만 콜라이더 오브젝트를 풀에서 꺼내 세운다.
// 보는 위치는 내 플레이어, 없으면 로비 카메라다. 다른 칸으로 옮겼거나 숲이 바뀌었을 때만 다시 고른다.
public class TreeSpawner : MonoBehaviour
{
    [SerializeField] private Transform _treeRoot;

    [Header("풀")]
    [SerializeField] private int _poolDefaultCapacity = 100;
    [SerializeField] private int _poolMaxSize = 200;

    // 지금 콜라이더가 서 있는 나무(번호 → 오브젝트)
    private readonly Dictionary<int, CapsuleCollider> _active = new();
    // 둘레에 있어야 할 서 있는 나무
    private readonly HashSet<int> _wanted = new();
    // 아직 못 꺼낸 나무. 먼 것부터 쌓아 끝(가까운 것)부터 꺼낸다.
    private readonly List<int> _pending = new();
    private readonly List<int> _releaseBuffer = new();

    private IForest _forest;
    private ForestRenderSettings _render;
    private ILocalPlayer _localPlayer;
    private LobbyCamera _lobbyCamera;
    private TreePool _pool;
    private Vector2Int _lastCell;
    private bool _isDirty = true;

    /// <summary>둘레에 세울 콜라이더를 모두 세웠는지.</summary>
    public bool IsSettled => !_isDirty && _pending.Count == 0;

    private void Awake()
    {
        Transform _root = _treeRoot != null ? _treeRoot : transform;
        _pool = new TreePool(_root, _poolDefaultCapacity, _poolMaxSize);
    }

    [Inject]
    public void Construct(IForest _forest, ForestRenderSettings _render, ILocalPlayer _localPlayer, LobbyCamera _lobbyCamera)
    {
        this._forest = _forest;
        this._render = _render;
        this._localPlayer = _localPlayer;
        this._lobbyCamera = _lobbyCamera;

        _forest.OnSpawned.Subscribe(_ => HandleForestSpawned()).AddTo(this);
        _forest.OnTreeFelled.Subscribe(HandleTreeFelled).AddTo(this);

        Observable.Interval(TimeSpan.FromSeconds(_render.ColliderCheckSeconds))
            .Subscribe(_ => CheckViewer())
            .AddTo(this);

        // 꺼낼 나무가 쌓였을 때만 한 프레임에 정해진 수씩 꺼낸다.
        Observable.EveryUpdate()
            .Where(_ => _pending.Count > 0)
            .Subscribe(_ => SpawnPending())
            .AddTo(this);
    }

    private Vector3 ViewerPosition()
    {
        CoopPlayer _player = _localPlayer?.Player.CurrentValue;
        if (_player != null)
        {
            return _player.transform.position;
        }

        return _lobbyCamera != null ? _lobbyCamera.transform.position : transform.position;
    }

    private void HandleForestSpawned()
    {
        // 새 숲(스냅샷·처음부터): 지금 꺼내 둔 나무는 번호가 다른 나무일 수 있으므로 모두 돌려주고 다시 고른다.
        foreach (CapsuleCollider _tree in _active.Values)
        {
            _pool.Release(_tree);
        }

        _active.Clear();
        _wanted.Clear();
        _pending.Clear();
        _isDirty = true;
        CheckViewer();
    }

    /// <summary>다음 확인 주기를 기다리지 않고 지금 자리 둘레를 고른다.</summary>
    public void CheckViewer()
    {
        if (_forest.Stage == null)
        {
            return;
        }

        Vector3 _viewer = ViewerPosition();
        float _spacing = _forest.Grid.Spacing;
        Vector2Int _cell = new(Mathf.FloorToInt(_viewer.x / _spacing), Mathf.FloorToInt(_viewer.z / _spacing));
        if (!_isDirty && _cell == _lastCell)
        {
            return;
        }

        _isDirty = false;
        _lastCell = _cell;
        Refresh(_viewer);
    }

    private void Refresh(Vector3 _viewer)
    {
        NearSet.Compute(_forest.Grid, _forest.State, _viewer, _render.ColliderRadius, _wanted);

        // 멀어진 나무는 풀로 돌려준다.
        foreach (KeyValuePair<int, CapsuleCollider> _entry in _active)
        {
            if (!_wanted.Contains(_entry.Key))
            {
                _releaseBuffer.Add(_entry.Key);
            }
        }

        foreach (int _index in _releaseBuffer)
        {
            _pool.Release(_active[_index]);
            _active.Remove(_index);
        }

        _releaseBuffer.Clear();

        // 새로 들어온 나무는 가까운 것부터 꺼내도록 먼 것부터 쌓는다.
        _pending.Clear();
        foreach (int _index in _wanted)
        {
            if (!_active.ContainsKey(_index))
            {
                _pending.Add(_index);
            }
        }

        Vector2 _flat = new(_viewer.x, _viewer.z);
        ForestGrid _grid = _forest.Grid;
        _pending.Sort((_a, _b) => (_grid.CellCenter(_b) - _flat).sqrMagnitude.CompareTo((_grid.CellCenter(_a) - _flat).sqrMagnitude));
    }

    private void SpawnPending()
    {
        int _budget = _render.CollidersPerFrame;
        while (_budget > 0 && _pending.Count > 0)
        {
            int _index = _pending[^1];
            _pending.RemoveAt(_pending.Count - 1);
            if (!_wanted.Contains(_index) || _active.ContainsKey(_index) || !_forest.IsStanding(_index))
            {
                continue;
            }

            TreePlacement _placement = _forest.PlacementOf(_index);
            TreeData _data = _forest.DataFor(_placement);
            if (_data == null || _data.Prefab == null)
            {
                continue;
            }

            CapsuleCollider _tree = _pool.Get(_data.Prefab);
            if (_tree == null)
            {
                continue;
            }

            _tree.transform.SetPositionAndRotation(_placement.Position, Quaternion.Euler(0f, _placement.Yaw, 0f));
            _tree.transform.localScale = Vector3.one * _placement.Scale;
            _active[_index] = _tree;
            _budget--;
        }
    }

    private void HandleTreeFelled(ForestHit _hit)
    {
        _wanted.Remove(_hit.Index);
        if (_active.Remove(_hit.Index, out CapsuleCollider _tree))
        {
            _pool.Release(_tree);
        }
    }
}
