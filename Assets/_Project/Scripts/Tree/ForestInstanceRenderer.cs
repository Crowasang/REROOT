using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer;

// 근처(TreeSpawner의 오브젝트) 너머의 숲과 땅 소품을 그린다. 보이는 거리 안 칸(청크)의 나무마다 풀(ForestRendererPool)에서 렌더러 하나를 꺼내 두고,
// 화면 밖·가려진 나무 빼기와 먼 나무 단순화(메시 LOD)는 GPU Resident Drawer가 한 그루씩 한다. 그 너머는 그리지 않고 거리 안개가 가린다.
// 칸은 가까운 것부터 정해진 수씩 나눠 세우고, 나무가 쓰러지거나 근처 집합이 바뀌면 그 나무 하나만 켜고 끈다.
public class ForestInstanceRenderer : MonoBehaviour
{
    private sealed class Chunk
    {
        public int Index;
        // 다음에 세울 자리. LastSlot까지 다 세웠으면 끝.
        public int NextSlot;
        public int EndSlot;
        // 땅 소품(멀어지면 비운다)
        public List<(ForestModel Model, MeshRenderer Renderer)> Props;
    }

    private readonly Dictionary<int, Chunk> _chunks = new();
    private readonly Dictionary<int, (ForestModel Model, MeshRenderer Renderer)> _trees = new();
    private readonly List<Chunk> _loading = new();
    private readonly List<Chunk> _farChunks = new();

    private IForest _forest;
    private ForestRenderSettings _render;
    private TreeSpawner _treeSpawner;
    private ILocalPlayer _localPlayer;
    private LobbyCamera _lobbyCamera;
    private ForestModels _models;
    private ForestRendererPool _pool;
    private Func<int, TreePlacement> _placementOf;
    private Comparison<Chunk> _farFirst;
    private float _trunkRadius;
    private Vector3 _viewer;
    private int _viewerChunk = -1;

    private ForestModel[] _propModels;
    private Matrix4x4[] _propLocals;
    private List<Matrix4x4>[] _propBuffer;

    [Inject]
    public void Construct(IForest _forest, ForestRenderSettings _render, CoopSettings _settings, TreeSpawner _treeSpawner, ILocalPlayer _localPlayer, LobbyCamera _lobbyCamera, ForestModels _models)
    {
        this._forest = _forest;
        this._render = _render;
        this._treeSpawner = _treeSpawner;
        this._localPlayer = _localPlayer;
        this._lobbyCamera = _lobbyCamera;
        this._models = _models;
        _pool = new ForestRendererPool(transform, gameObject.layer);
        // 매 프레임 할당하지 않도록 대리자를 한 번만 만든다.
        _placementOf = _forest.PlacementOf;
        _farFirst = (_a, _b) => DistanceTo(_b).CompareTo(DistanceTo(_a));
        _trunkRadius = _settings.TreeTrunkRadius;
        BindProps();
        ApplyFog();

        _forest.OnSpawned.Subscribe(_ => Clear()).AddTo(this);
        _forest.OnTreeFelled.Subscribe(_hit => HideTree(_hit.Index)).AddTo(this);
        // 근처 오브젝트로 들어오거나 빠진 나무만 켜고 끈다(같은 나무를 두 번 그리거나 빈자리가 남지 않게).
        _treeSpawner.OnNearSetChanged.Subscribe(HandleNearChanged).AddTo(this);
        Observable.EveryUpdate().Subscribe(_ => Refresh()).AddTo(this);
    }

    private void ApplyFog()
    {
        // 보이는 거리 끝에서 안개가 완전히 덮어, 그리지 않는 먼 숲의 끝이 보이지 않게 한다.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = _render.FogStart;
        RenderSettings.fogEndDistance = Mathf.Max(_render.FogStart + 1f, _render.FogEnd);
    }

    private void BindProps()
    {
        IReadOnlyList<GroundPropKind> _kinds = _render.GroundProps;
        _propModels = new ForestModel[_kinds.Count];
        _propLocals = new Matrix4x4[_kinds.Count];
        _propBuffer = new List<Matrix4x4>[_kinds.Count];
        for (int _kind = 0; _kind < _kinds.Count; _kind++)
        {
            _propModels[_kind] = _models.Get(_kinds[_kind].Prefab);
            _propLocals[_kind] = _propModels[_kind]?.Local ?? Matrix4x4.identity;
            _propBuffer[_kind] = new List<Matrix4x4>();
        }
    }

    // 새 숲: 같은 번호가 다른 나무일 수 있으므로 모두 거두고 다시 세운다.
    private void Clear()
    {
        foreach ((ForestModel _model, MeshRenderer _renderer) in _trees.Values)
        {
            _pool.Release(_model, _renderer);
        }

        _trees.Clear();
        foreach (Chunk _chunk in _chunks.Values)
        {
            ReleaseProps(_chunk);
        }

        _chunks.Clear();
        _loading.Clear();
        _viewerChunk = -1;
    }

    private void Refresh()
    {
        if (_forest.Stage == null)
        {
            return;
        }

        CoopPlayer _player = _localPlayer.Player.CurrentValue;
        Component _view = _player != null && _player.Camera != null ? _player.Camera : _lobbyCamera;
        if (_view == null)
        {
            return;
        }

        _viewer = _view.transform.position;
        // 4분의 1칸을 옮길 때마다 둘레 칸을 다시 고른다.
        int _cell = ViewerCell();
        if (_cell != _viewerChunk)
        {
            _viewerChunk = _cell;
            SelectChunks();
        }

        ReleaseOneFarChunk();
        Load();
    }

    private int ViewerCell()
    {
        float _step = _forest.Grid.ChunkBounds(0).size.x * 0.25f;
        return (Mathf.FloorToInt(_viewer.x / _step) + 32768) * 65536 + Mathf.FloorToInt(_viewer.z / _step) + 32768;
    }

    private void SelectChunks()
    {
        ForestGrid _grid = _forest.Grid;
        Bounds _first = _grid.ChunkBounds(0);
        float _size = _first.size.x;
        float _radius = _render.ViewDistance;
        int _last = _grid.ChunksPerSide - 1;
        int _minX = Mathf.Clamp(Mathf.FloorToInt((_viewer.x - _radius - _first.min.x) / _size), 0, _last);
        int _maxX = Mathf.Clamp(Mathf.FloorToInt((_viewer.x + _radius - _first.min.x) / _size), 0, _last);
        int _minZ = Mathf.Clamp(Mathf.FloorToInt((_viewer.z - _radius - _first.min.z) / _size), 0, _last);
        int _maxZ = Mathf.Clamp(Mathf.FloorToInt((_viewer.z + _radius - _first.min.z) / _size), 0, _last);
        for (int _z = _minZ; _z <= _maxZ; _z++)
        {
            for (int _x = _minX; _x <= _maxX; _x++)
            {
                int _index = _z * _grid.ChunksPerSide + _x;
                if (!_chunks.ContainsKey(_index) && DistanceTo(_index) <= _radius)
                {
                    int _start = _grid.FirstSlotOfChunk(_index);
                    Chunk _chunk = new() { Index = _index, NextSlot = _start, EndSlot = _start + _grid.SlotsPerChunk };
                    _chunks.Add(_index, _chunk);
                    _loading.Add(_chunk);
                }
            }
        }

        // 먼 것부터 두고 끝(가까운 것)부터 세운다.
        _loading.Sort(_farFirst);

        // 거둘 때는 여유를 두어 경계에서 오가며 다시 세우지 않게 한다.
        _farChunks.Clear();
        foreach (Chunk _chunk in _chunks.Values)
        {
            if (DistanceTo(_chunk) > _radius + _size * 0.5f)
            {
                _farChunks.Add(_chunk);
            }

            if (_chunk.Props != null && DistanceTo(_chunk) > _render.GroundPropDistance + _size * 0.5f)
            {
                ReleaseProps(_chunk);
            }
        }
    }

    // 한 프레임에 한 칸만 거두어 화면이 멈칫하지 않게 한다.
    private void ReleaseOneFarChunk()
    {
        if (_farChunks.Count == 0)
        {
            return;
        }

        Chunk _chunk = _farChunks[^1];
        _farChunks.RemoveAt(_farChunks.Count - 1);
        for (int _slot = _forest.Grid.FirstSlotOfChunk(_chunk.Index); _slot < _chunk.EndSlot; _slot++)
        {
            HideTree(_slot);
        }

        ReleaseProps(_chunk);
        _loading.Remove(_chunk);
        _chunks.Remove(_chunk.Index);
    }

    // 가까운 칸부터 나무를 세우고, 나무를 다 세운 칸 가운데 소품 거리 안인 칸 하나의 소품을 놓는다.
    private void Load()
    {
        int _budget = _render.TreesPerFrame;
        while (_budget > 0 && _loading.Count > 0)
        {
            Chunk _chunk = _loading[^1];
            while (_budget > 0 && _chunk.NextSlot < _chunk.EndSlot)
            {
                if (ShowTree(_chunk.NextSlot++))
                {
                    _budget--;
                }
            }

            if (_chunk.NextSlot >= _chunk.EndSlot)
            {
                _loading.RemoveAt(_loading.Count - 1);
            }
        }

        if (_budget <= 0)
        {
            return;
        }

        foreach (Chunk _chunk in _chunks.Values)
        {
            if (_chunk.Props == null && DistanceTo(_chunk) <= _render.GroundPropDistance)
            {
                PlaceProps(_chunk);
                return;
            }
        }
    }

    private void HandleNearChanged(int _index)
    {
        if (_treeSpawner.IsNear(_index))
        {
            HideTree(_index);
        }
        else if (_chunks.TryGetValue(_forest.Grid.ChunkOf(_index), out Chunk _chunk) && _index < _chunk.NextSlot)
        {
            ShowTree(_index);
        }
    }

    private bool ShowTree(int _index)
    {
        if (!_forest.IsStanding(_index) || _treeSpawner.IsNear(_index) || _trees.ContainsKey(_index))
        {
            return false;
        }

        TreePlacement _placement = _forest.PlacementOf(_index);
        ForestModel _model = _models.Get(_forest.DataFor(_placement));
        if (_model == null)
        {
            return false;
        }

        Matrix4x4 _root = Matrix4x4.TRS(_placement.Position, Quaternion.Euler(0f, _placement.Yaw, 0f), Vector3.one * _placement.Scale);
        _trees.Add(_index, (_model, _pool.Get(_model, _root * _model.Local, true, _render.FarTreeLodBias)));
        return true;
    }

    private void HideTree(int _index)
    {
        if (_trees.Remove(_index, out (ForestModel Model, MeshRenderer Renderer) _tree))
        {
            _pool.Release(_tree.Model, _tree.Renderer);
        }
    }

    // 소품은 쓰러짐과 상관없이 늘 같은 자리라 칸마다 한 번만 놓는다.
    private void PlaceProps(Chunk _chunk)
    {
        _chunk.Props = new List<(ForestModel, MeshRenderer)>();
        GroundPropPlacement.Build(_chunk.Index, _forest.Grid, _forest.Seed, _placementOf, _trunkRadius, _render.GroundProps, _propLocals, _propBuffer);
        for (int _kind = 0; _kind < _propBuffer.Length; _kind++)
        {
            ForestModel _model = _propModels[_kind];
            if (_model == null)
            {
                continue;
            }

            foreach (Matrix4x4 _matrix in _propBuffer[_kind])
            {
                _chunk.Props.Add((_model, _pool.Get(_model, _matrix, _render.GroundProps[_kind].CastShadows, _render.GroundPropLodBias)));
            }
        }
    }

    private void ReleaseProps(Chunk _chunk)
    {
        if (_chunk.Props == null)
        {
            return;
        }

        foreach ((ForestModel _model, MeshRenderer _renderer) in _chunk.Props)
        {
            _pool.Release(_model, _renderer);
        }

        _chunk.Props = null;
    }

    private float DistanceTo(Chunk _chunk) => DistanceTo(_chunk.Index);

    // 보는 위치에서 칸까지의 바닥 거리(칸 안이면 0)
    private float DistanceTo(int _chunk)
    {
        Bounds _bounds = _forest.Grid.ChunkBounds(_chunk);
        float _dx = Mathf.Max(0f, Mathf.Abs(_viewer.x - _bounds.center.x) - _bounds.extents.x);
        float _dz = Mathf.Max(0f, Mathf.Abs(_viewer.z - _bounds.center.z) - _bounds.extents.z);
        return Mathf.Sqrt(_dx * _dx + _dz * _dz);
    }
}
