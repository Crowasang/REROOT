using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using VContainer;

// 숲과 땅 소품을 그린다. 보이는 거리 안 칸(청크)의 나무마다 풀(ForestRendererPool)에서 렌더러 하나를 꺼내 두고,
// 화면 밖·가려진 나무 빼기와 먼 나무 단순화(메시 LOD)는 GPU Resident Drawer가 한 그루씩 한다. 그 너머는 그리지 않고 거리 안개가 가린다.
// 칸은 가까운 것부터 정해진 수씩 나눠 세우고, 나무가 쓰러지면 그 나무 하나만 거둔다. 렌더러는 켜고 끄지 않고 옮기기만 한다(ForestRendererPool).
public class ForestInstanceRenderer : MonoBehaviour, INearTrees
{
    // 다 세운 숲이 실제로 한 번 그려질 때까지 기다리는 프레임 수
    private const int SHOWN_FRAMES = 2;

    private sealed class Chunk
    {
        public int Index;
        // 다음에 세울 자리. LastSlot까지 다 세웠으면 끝.
        public int NextSlot;
        public int EndSlot;
        // 거두는 중이면 다음에 거둘 자리(0 = 거두는 중이 아님)
        public int ReleaseSlot;
        // 땅 소품(멀어지면 비운다)
        public List<(ForestModel Model, Transform Instance)> Props;
    }

    private readonly Dictionary<int, Chunk> _chunks = new();
    private readonly Dictionary<int, (ForestModel Model, Transform Instance)> _trees = new();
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
    // 소품을 아직 못 놓은 가까운 칸이 있을 수 있다.
    private bool _hasMissingProps;
    // 로딩 화면이 떠 있는 동안(한꺼번에 많이 세운다)
    private bool _isLoading = true;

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
        // 안개에 완전히 묻힌 캐릭터는 그리지 않는다.
        _localPlayer.Player.Where(_player => _player != null)
            .Subscribe(_player => CharacterCulling.Limit(_player.Camera, RenderSettings.fogEndDistance)).AddTo(this);

        _forest.OnSpawned.Subscribe(_ => Clear()).AddTo(this);
        _forest.OnTreeFelled.Subscribe(_hit => HideTree(_hit.Index)).AddTo(this);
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
        foreach ((ForestModel _model, Transform _instance) in _trees.Values)
        {
            _pool.Release(_model, _instance);
        }

        _trees.Clear();
        foreach (Chunk _chunk in _chunks.Values)
        {
            ReleaseProps(_chunk);
        }

        _chunks.Clear();
        _loading.Clear();
        _farChunks.Clear();
        _viewerChunk = -1;
        _isLoading = true;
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

        ReleaseFarChunks();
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

        // 거둘 때는 여유를 두어 경계에서 오가며 다시 세우지 않게 한다.
        _farChunks.Clear();
        foreach (Chunk _chunk in _chunks.Values)
        {
            if (DistanceTo(_chunk) > _radius + _size * 0.5f)
            {
                _farChunks.Add(_chunk);
            }
            else if (_chunk.ReleaseSlot > 0)
            {
                // 거두다가 되돌아왔다: 처음부터 다시 세운다(남아 있는 나무는 건너뛴다).
                _chunk.ReleaseSlot = 0;
                _chunk.NextSlot = _grid.FirstSlotOfChunk(_chunk.Index);
                _loading.Add(_chunk);
            }

            if (_chunk.Props != null && DistanceTo(_chunk) > _render.GroundPropDistance + _size * 0.5f)
            {
                ReleaseProps(_chunk);
            }
        }

        // 먼 것부터 두고 끝(가까운 것)부터 세운다.
        _loading.Sort(_farFirst);
        _hasMissingProps = true;
    }

    // 멀어진 칸은 정해진 수씩 나눠 거둔다. 안개 너머라 조금 늦게 사라져도 보이지 않는다.
    private void ReleaseFarChunks()
    {
        int _budget = _render.TreesPerFrame;
        while (_budget > 0 && _farChunks.Count > 0)
        {
            Chunk _chunk = _farChunks[^1];
            if (_chunk.ReleaseSlot == 0)
            {
                _chunk.ReleaseSlot = _forest.Grid.FirstSlotOfChunk(_chunk.Index) + 1;
                _loading.Remove(_chunk);
                ReleaseProps(_chunk);
            }

            // ReleaseSlot은 0과 구별되게 자리보다 1 크다.
            while (_budget > 0 && _chunk.ReleaseSlot <= _chunk.EndSlot)
            {
                if (HideTree(_chunk.ReleaseSlot - 1))
                {
                    _budget--;
                }

                _chunk.ReleaseSlot++;
            }

            if (_chunk.ReleaseSlot > _chunk.EndSlot)
            {
                _farChunks.RemoveAt(_farChunks.Count - 1);
                _chunks.Remove(_chunk.Index);
            }
        }
    }

    // 가까운 칸부터 나무를 세우고, 나무를 다 세웠으면 소품 거리 안인 칸 하나의 소품을 놓는다.
    private void Load()
    {
        int _budget = _isLoading ? _render.LoadingTreesPerFrame : _render.TreesPerFrame;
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

        if (_budget <= 0 || !_hasMissingProps)
        {
            return;
        }

        foreach (Chunk _chunk in _chunks.Values)
        {
            if (_chunk.Props == null && _chunk.ReleaseSlot == 0 && DistanceTo(_chunk) <= _render.GroundPropDistance)
            {
                PlaceProps(_chunk);
                return;
            }
        }

        _hasMissingProps = false;
    }

    /// <summary>지금 자리 둘레의 콜라이더와 보이는 숲을 모두 세우고 한 번 그려질 때까지 기다린다.</summary>
    public async UniTask WaitShownAsync(CancellationToken _token)
    {
        _treeSpawner.CheckViewer();
        await UniTask.WaitUntil(() => _treeSpawner.IsSettled && _viewerChunk != -1 && _loading.Count == 0 && !_hasMissingProps, cancellationToken: _token);
        await PrewarmAsync(_token);
        _isLoading = false;
        await UniTask.DelayFrame(SHOWN_FRAMES, cancellationToken: _token);
#if UNITY_EDITOR
        // 에디터는 처음 쓰는 셰이더를 뒤에서 준비하는 동안 하늘색으로 그린다(빌드에는 없음). 그동안 로딩 화면이 가린다.
        await UniTask.WaitUntil(() => !UnityEditor.ShaderUtil.anythingCompiling, cancellationToken: _token);
#endif
    }

    // 많이 벤 숲에서 시작하면 둘레에 나무가 적어, 숲으로 다가갈 때 렌더러를 수천 개 새로 만들게 된다(프레임마다 숲 목록을 다시 만들어 끊긴다).
    // 빽빽한 숲에 서 있을 때 필요한 만큼을 로딩 화면 뒤에서 미리 만들어 둔다.
    private async UniTask PrewarmAsync(CancellationToken _token)
    {
        // 거둘 때 두는 여유(칸 절반)까지 더한다.
        float _margin = _forest.Grid.ChunkBounds(0).size.x * 0.5f;
        await PrewarmAsync(_models.Get(_forest.Stage.PrimaryTree), _forest.Grid.SlotsInReach(_render.ViewDistance + _margin), true, _render.FarTreeLodBias, _token);
        int _propSlots = _forest.Grid.SlotsInReach(_render.GroundPropDistance + _margin);
        for (int _kind = 0; _kind < _propModels.Length; _kind++)
        {
            GroundPropKind _prop = _render.GroundProps[_kind];
            await PrewarmAsync(_propModels[_kind], Mathf.CeilToInt(_propSlots * _prop.ChancePerSlot), _prop.CastShadows, _render.GroundPropLodBias, _token);
        }
    }

    private async UniTask PrewarmAsync(ForestModel _model, int _total, bool _castShadows, float _lodBias, CancellationToken _token)
    {
        while (_model != null && _pool.Prewarm(_model, _total, _castShadows, _lodBias, _render.LoadingTreesPerFrame) > 0)
        {
            await UniTask.Yield(_token);
        }
    }

    private bool ShowTree(int _index)
    {
        if (!_forest.IsStanding(_index) || _trees.ContainsKey(_index))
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

    private bool HideTree(int _index)
    {
        if (!_trees.Remove(_index, out (ForestModel Model, Transform Instance) _tree))
        {
            return false;
        }

        _pool.Release(_tree.Model, _tree.Instance);
        return true;
    }

    // 소품은 쓰러짐과 상관없이 늘 같은 자리라 칸마다 한 번만 놓는다.
    private void PlaceProps(Chunk _chunk)
    {
        _chunk.Props = new List<(ForestModel, Transform)>();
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

        foreach ((ForestModel _model, Transform _instance) in _chunk.Props)
        {
            _pool.Release(_model, _instance);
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
