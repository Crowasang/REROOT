using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;

// 근처(오브젝트) 너머의 숲을 GPU 인스턴싱으로 그린다. 보이는 거리 안이면서 카메라 시야에 든 칸(청크)만,
// 나무 종류마다 한 번씩 Graphics.RenderMeshInstanced로 그린다. 그 너머는 그리지 않고 거리 안개가 가린다.
// 칸 목록(ChunkInstanceCache)은 칸이 거리 안으로 들어올 때·그 칸에서 나무가 쓰러질 때·근처 집합이 바뀔 때만 다시 만든다.
// 땅 소품(ForestRenderSettings.GroundProps)도 같은 칸 순회에서 소품 거리 안만 그린다(GroundPropPlacement·GroundPropCache, 칸마다 한 번 만듦).
public class ForestInstanceRenderer : MonoBehaviour
{
    private const int KIND_PRIMARY = 0;
    private const int KIND_SECONDARY = 1;
    private const int KIND_RELIC = 2;
    // 이 번호부터 오염 단계마다 한 종류(StageData.CorruptedTreeAt)
    private const int KIND_CORRUPTED = 3;

    private ChunkInstanceCache _cache = new(KIND_CORRUPTED);
    private readonly Plane[] _frustum = new Plane[6];
    private Mesh[] _meshes = new Mesh[KIND_CORRUPTED];
    private Material[] _materials = new Material[KIND_CORRUPTED];
    private Matrix4x4[] _kindLocals = new Matrix4x4[KIND_CORRUPTED];
    // 크기 1일 때 나무 키(m). 칸 경계 상자 높이로 쓴다.
    private float[] _heights = new float[KIND_CORRUPTED];
    private float _maxHeight;

    private IForest _forest;
    private ForestRenderSettings _render;
    private TreeSpawner _treeSpawner;
    private ILocalPlayer _localPlayer;
    private LobbyCamera _lobbyCamera;
    private Func<int, TreePlacement> _placementOf;
    private Func<TreePlacement, int> _kindOf;
    private Func<int, bool> _isNear;
    private Func<int, bool> _isTooFar;
    private Vector3 _viewer;
    private bool _hasSecondary;
    private float _maxScale = 1f;

    // 땅 소품(풀·고사리·돌·그루터기). 칸마다 한 번 만들고 소품 거리 안에서만 그린다.
    private GroundPropCache _propCache;
    private Mesh[] _propMeshes;
    private Material[] _propMaterials;
    private Matrix4x4[] _propLocals;
    private Action<int, List<Matrix4x4>[]> _buildProps;
    private Func<int, bool> _isTooFarForProps;
    private float _trunkRadius;
    private PurifyMaterials _purify;
    private RelicSettings _relics;

    [Inject]
    public void Construct(IForest _forest, ForestRenderSettings _render, CoopSettings _settings, TreeSpawner _treeSpawner, ILocalPlayer _localPlayer, LobbyCamera _lobbyCamera, PurifyMaterials _purify, RelicSettings _relics)
    {
        this._forest = _forest;
        this._render = _render;
        _maxScale = _settings.TreeBaseScale * (1f + _settings.TreeScaleVariation);
        this._treeSpawner = _treeSpawner;
        this._localPlayer = _localPlayer;
        this._lobbyCamera = _lobbyCamera;
        this._purify = _purify;
        this._relics = _relics;

        // 매 프레임 할당하지 않도록 대리자를 한 번만 만든다.
        _placementOf = _forest.PlacementOf;
        _kindOf = KindOf;
        _isNear = _treeSpawner.IsNear;
        _isTooFar = IsTooFar;
        _trunkRadius = _settings.TreeTrunkRadius;
        _buildProps = BuildProps;
        _isTooFarForProps = IsTooFarForProps;
        BindProps();

        ApplyFog();

        _forest.OnSpawned.Subscribe(_ => HandleForestSpawned()).AddTo(this);
        _forest.OnTreeFelled.Subscribe(_hit => _cache.MarkDirty(_forest.Grid.ChunkOf(_hit.Index))).AddTo(this);
        // 근처 오브젝트로 들어오거나 빠진 나무의 칸만 다시 만든다(같은 나무를 두 번 그리거나 빈자리가 남지 않게).
        _treeSpawner.OnNearSetChanged.Subscribe(_index => _cache.MarkDirty(_forest.Grid.ChunkOf(_index))).AddTo(this);
        Observable.EveryUpdate().Subscribe(_ => Draw()).AddTo(this);
    }

    private void ApplyFog()
    {
        // 보이는 거리 끝에서 안개가 완전히 덮어, 그리지 않는 먼 숲의 끝이 보이지 않게 한다.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = _render.FogStart;
        RenderSettings.fogEndDistance = Mathf.Max(_render.FogStart + 1f, _render.FogEnd);
    }

    private void HandleForestSpawned()
    {
        _propCache?.ReleaseWhere(_ => true);
        StageData _stage = _forest.Stage;
        ResizeKinds(KIND_CORRUPTED + (_stage != null ? _stage.CorruptedCount : 0));
        _hasSecondary = _stage != null && _stage.SecondaryTree != null;
        BindKind(KIND_PRIMARY, _stage != null ? _stage.PrimaryTree : null);
        BindKind(KIND_SECONDARY, _hasSecondary ? _stage.SecondaryTree : null);
        BindKind(KIND_RELIC, _relics.Tree);
        for (int _kind = KIND_CORRUPTED; _kind < _meshes.Length; _kind++)
        {
            BindKind(_kind, _stage.CorruptedTreeAt(_kind - KIND_CORRUPTED + 1));
        }

        _maxHeight = Mathf.Max(_heights);
    }

    // 새 숲의 종류 수에 맞춰 목록을 새로 만든다. 지난 숲의 칸 목록은 여기서 모두 버린다.
    private void ResizeKinds(int _count)
    {
        _cache = new ChunkInstanceCache(_count);
        _meshes = new Mesh[_count];
        _materials = new Material[_count];
        _kindLocals = new Matrix4x4[_count];
        _heights = new float[_count];
    }

    // 종류의 메시·재질·모델 기준 행렬을 프리팹에서 가져온다. 프리팹은 메시 하나·재질 하나다.
    private void BindKind(int _kind, TreeData _data)
    {
        _meshes[_kind] = null;
        _materials[_kind] = null;
        if (_data == null || _data.Prefab == null)
        {
            return;
        }

        MeshFilter _filter = _data.Prefab.GetComponentInChildren<MeshFilter>(true);
        MeshRenderer _renderer = _filter != null ? _filter.GetComponent<MeshRenderer>() : null;
        if (_filter == null || _filter.sharedMesh == null || _renderer == null || _renderer.sharedMaterial == null)
        {
            Debug.LogWarning($"[ForestInstanceRenderer] {_data.name} 프리팹에 메시·재질이 없어 먼 나무를 그리지 않는다.", this);
            return;
        }

        Transform _root = _data.Prefab.transform;
        _kindLocals[_kind] = _root.worldToLocalMatrix * _filter.transform.localToWorldMatrix;
        _meshes[_kind] = _filter.sharedMesh;
        _materials[_kind] = _purify.Get(_renderer.sharedMaterial);
        _materials[_kind].enableInstancing = true;

        Bounds _bounds = _filter.sharedMesh.bounds;
        float _top = 0f;
        for (int _corner = 0; _corner < 8; _corner++)
        {
            Vector3 _point = _bounds.center + Vector3.Scale(_bounds.extents, new Vector3(
                (_corner & 1) == 0 ? -1f : 1f, (_corner & 2) == 0 ? -1f : 1f, (_corner & 4) == 0 ? -1f : 1f));
            _top = Mathf.Max(_top, _kindLocals[_kind].MultiplyPoint3x4(_point).y);
        }

        _heights[_kind] = _top;
    }

    private int KindOf(TreePlacement _placement)
    {
        if (_placement.IsRelic && _meshes[KIND_RELIC] != null)
        {
            return KIND_RELIC;
        }

        int _corrupted = KIND_CORRUPTED + _placement.Corruption - 1;
        if (_placement.Corruption > 0 && _meshes[_corrupted] != null)
        {
            return _corrupted;
        }

        int _kind = _placement.IsSecondary && _hasSecondary ? KIND_SECONDARY : KIND_PRIMARY;
        return _meshes[_kind] != null ? _kind : -1;
    }

    private Camera ViewCamera()
    {
        CoopPlayer _player = _localPlayer.Player.CurrentValue;
        if (_player != null && _player.Camera != null)
        {
            return _player.Camera;
        }

        return _lobbyCamera != null ? _lobbyCamera.GetComponent<Camera>() : null;
    }

    private void Draw()
    {
        if (_forest.Stage == null)
        {
            return;
        }

        Camera _camera = ViewCamera();
        if (_camera == null)
        {
            return;
        }

        ForestGrid _grid = _forest.Grid;
        _viewer = _camera.transform.position;
        Bounds _firstChunk = _grid.ChunkBounds(0);
        float _chunkSize = _firstChunk.size.x;

        _cache.ReleaseWhere(_isTooFar);
        _propCache?.ReleaseWhere(_isTooFarForProps);

        GeometryUtility.CalculateFrustumPlanes(_camera, _frustum);
        float _viewDistance = _render.ViewDistance;
        float _height = _maxHeight * _maxScale + 1f;
        int _builds = _render.ChunkBuildsPerFrame;

        GetChunkRange(_grid, _firstChunk.min, _chunkSize, _viewDistance, out int _minX, out int _maxX, out int _minZ, out int _maxZ);
        for (int _z = _minZ; _z <= _maxZ; _z++)
        {
            for (int _x = _minX; _x <= _maxX; _x++)
            {
                int _chunk = _z * _grid.ChunksPerSide + _x;
                Bounds _bounds = _grid.ChunkBounds(_chunk);
                float _distance = FlatDistance(_bounds, _viewer);
                if (_distance > _viewDistance)
                {
                    continue;
                }

                _bounds.center = new Vector3(_bounds.center.x, _height * 0.5f, _bounds.center.z);
                _bounds.size = new Vector3(_bounds.size.x, _height, _bounds.size.z);
                if (!GeometryUtility.TestPlanesAABB(_frustum, _bounds))
                {
                    continue;
                }

                // 이번 프레임 다시 만들 예산이 없으면 지난 목록으로라도 그린다(칸이 통째로 사라지지 않게).
                if (_cache.TryPrepare(_chunk, ref _builds, _grid, _forest.State, _placementOf, _kindOf, _isNear, _kindLocals))
                {
                    DrawChunk(_chunk, _bounds);
                }

                if (_propCache != null && _distance <= _render.GroundPropDistance && _propCache.TryPrepare(_chunk, ref _builds, _buildProps))
                {
                    DrawProps(_chunk, _bounds);
                }
            }
        }
    }

    private void DrawChunk(int _chunk, Bounds _bounds)
    {
        if (!_cache.TryGet(_chunk, out var _perKind))
        {
            return;
        }

        for (int _kind = 0; _kind < _meshes.Length; _kind++)
        {
            if (_meshes[_kind] == null || _perKind[_kind].Count == 0)
            {
                continue;
            }

            var _params = new RenderParams(_materials[_kind])
            {
                worldBounds = _bounds,
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true,
                layer = gameObject.layer,
            };
            Graphics.RenderMeshInstanced(_params, _meshes[_kind], 0, _perKind[_kind]);
        }
    }

    // 땅 소품 종류마다 메시·재질·모델 기준 행렬을 프리팹에서 가져온다. 그릴 수 있는 종류가 하나도 없으면 소품을 그리지 않는다.
    private void BindProps()
    {
        IReadOnlyList<GroundPropKind> _kinds = _render.GroundProps;
        int _count = _kinds.Count;
        _propMeshes = new Mesh[_count];
        _propMaterials = new Material[_count];
        _propLocals = new Matrix4x4[_count];
        bool _any = false;
        for (int _kind = 0; _kind < _count; _kind++)
        {
            _propLocals[_kind] = Matrix4x4.identity;
            GameObject _prefab = _kinds[_kind].Prefab;
            MeshFilter _filter = _prefab != null ? _prefab.GetComponentInChildren<MeshFilter>(true) : null;
            MeshRenderer _renderer = _filter != null ? _filter.GetComponent<MeshRenderer>() : null;
            if (_filter == null || _filter.sharedMesh == null || _renderer == null || _renderer.sharedMaterial == null)
            {
                continue;
            }

            _propLocals[_kind] = _prefab.transform.worldToLocalMatrix * _filter.transform.localToWorldMatrix;
            _propMeshes[_kind] = _filter.sharedMesh;
            _propMaterials[_kind] = _purify.Get(_renderer.sharedMaterial);
            _propMaterials[_kind].enableInstancing = true;
            _any = true;
        }

        _propCache = _any ? new GroundPropCache(_count) : null;
    }

    private void BuildProps(int _chunk, List<Matrix4x4>[] _perKind)
    {
        GroundPropPlacement.Build(_chunk, _forest.Grid, _forest.Seed, _placementOf, _trunkRadius, _render.GroundProps, _propLocals, _perKind);
    }

    private void DrawProps(int _chunk, Bounds _bounds)
    {
        if (!_propCache.TryGet(_chunk, out List<Matrix4x4>[] _perKind))
        {
            return;
        }

        IReadOnlyList<GroundPropKind> _kinds = _render.GroundProps;
        for (int _kind = 0; _kind < _perKind.Length; _kind++)
        {
            if (_propMeshes[_kind] == null || _perKind[_kind].Count == 0)
            {
                continue;
            }

            var _params = new RenderParams(_propMaterials[_kind])
            {
                worldBounds = _bounds,
                shadowCastingMode = _kinds[_kind].CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
            };
            Graphics.RenderMeshInstanced(_params, _propMeshes[_kind], 0, _perKind[_kind]);
        }
    }

    private bool IsTooFarForProps(int _chunk)
    {
        Bounds _bounds = _forest.Grid.ChunkBounds(_chunk);
        return FlatDistance(_bounds, _viewer) > _render.GroundPropDistance + _bounds.size.x;
    }

    // 보는 위치에서 반지름 안에 걸칠 수 있는 칸 번호 범위(격자 밖은 자른다)
    private void GetChunkRange(ForestGrid _grid, Vector3 _gridMin, float _chunkSize, float _radius, out int _minX, out int _maxX, out int _minZ, out int _maxZ)
    {
        int _last = _grid.ChunksPerSide - 1;
        _minX = Mathf.Clamp(Mathf.FloorToInt((_viewer.x - _radius - _gridMin.x) / _chunkSize), 0, _last);
        _maxX = Mathf.Clamp(Mathf.FloorToInt((_viewer.x + _radius - _gridMin.x) / _chunkSize), 0, _last);
        _minZ = Mathf.Clamp(Mathf.FloorToInt((_viewer.z - _radius - _gridMin.z) / _chunkSize), 0, _last);
        _maxZ = Mathf.Clamp(Mathf.FloorToInt((_viewer.z + _radius - _gridMin.z) / _chunkSize), 0, _last);
    }

    // 보이는 거리보다 한 칸 더 멀어진 칸은 목록을 버린다(경계에서 오가며 다시 만들지 않게 여유를 둔다).
    private bool IsTooFar(int _chunk)
    {
        Bounds _bounds = _forest.Grid.ChunkBounds(_chunk);
        return FlatDistance(_bounds, _viewer) > _render.ViewDistance + _bounds.size.x;
    }

    private static float FlatDistance(Bounds _bounds, Vector3 _point)
    {
        float _dx = Mathf.Max(0f, Mathf.Abs(_point.x - _bounds.center.x) - _bounds.extents.x);
        float _dz = Mathf.Max(0f, Mathf.Abs(_point.z - _bounds.center.z) - _bounds.extents.z);
        return Mathf.Sqrt(_dx * _dx + _dz * _dz);
    }
}
