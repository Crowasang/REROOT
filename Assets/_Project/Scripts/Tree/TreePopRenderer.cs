using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// 베인 나무가 튀어 오르며 도는 모습을 그린다. 나무마다 오브젝트를 만들지 않고 자리·방향·시작 시각만 기억해
/// 같은 모델끼리 한 번에(GPU 인스턴싱) 그린다. 맞는 순간은 번쩍이는 재질로 그린다.
/// GPU Resident Drawer를 안 거쳐 메시 단계가 저절로 안 낮아지므로, 거리와 튀는 수로 단계를 직접 고른다(TreePopDetail).
/// 한꺼번에 그리기는 forceMeshLod를 무시하므로 단계마다 따로 된 메시(MeshLodSplitter)를 그린다. 그림자는 가까운 나무만.
/// </summary>
public sealed class TreePopRenderer : IDisposable
{
    // RenderMeshInstanced 한 번에 그릴 수 있는 최대 수보다 작게
    private const int BATCH = 500;
    // 도는 중심 높이(나무 키의 비율)
    private const float PIVOT_RATIO = 0.4f;
    private static readonly int HIT_FLASH_ID = Shader.PropertyToID("_HitFlash");
    // 튀는 나무는 제 칸을 떠나므로 맞은 나무 지도(TreeHitReactor)를 읽지 않는다. 읽으면 지나가는 칸의 맞은 시각에 번쩍인다.
    private static readonly int HIT_REACT_ID = Shader.PropertyToID("_HitReact");

    private readonly struct Pop
    {
        public readonly TreePlacement Placement;
        public readonly Vector3 Direction;
        public readonly float StartTime;
        // 나무마다 조금씩 다르게 튀게 하는 배율
        public readonly float Vary;

        public Pop(TreePlacement _placement, Vector3 _direction, float _startTime, float _vary)
        {
            Placement = _placement;
            Direction = _direction;
            StartTime = _startTime;
            Vary = _vary;
        }
    }

    private sealed class Group
    {
        public readonly List<Pop> Pops = new();
        // 거리 구간마다 하나씩
        public readonly List<Matrix4x4>[] Normal;
        public readonly List<Matrix4x4>[] Flash;
        public Material Material;
        public Material FlashMaterial;
        // 메시 단계마다 하나씩(0번은 원본)
        public Mesh[] Meshes;

        public Group(int _bandCount)
        {
            Normal = CreateLists(_bandCount);
            Flash = CreateLists(_bandCount);
        }

        private static List<Matrix4x4>[] CreateLists(int _count)
        {
            List<Matrix4x4>[] _lists = new List<Matrix4x4>[_count];
            for (int _i = 0; _i < _count; _i++)
            {
                _lists[_i] = new List<Matrix4x4>();
            }

            return _lists;
        }
    }

    private readonly TreeFellEffect _effect;
    private readonly int _layer;
    private readonly Dictionary<ForestModel, Group> _groups = new();

    /// <summary>지금 튀고 있는 나무 수</summary>
    public int Count { get; private set; }

    public TreePopRenderer(TreeFellEffect _effect, int _layer)
    {
        this._effect = _effect;
        this._layer = _layer;
    }

    /// <summary>나무 하나를 direction(바닥 방향, 길이 1) 쪽으로 튀게 한다. 이미 최대 수가 튀고 있으면 건너뛴다.</summary>
    public void Add(ForestModel _model, TreePlacement _placement, Vector3 _direction, float _time)
    {
        if (_model == null || Count >= _effect.PopMaxCount)
        {
            return;
        }

        Group _group = GroupOf(_model);
        float _angle = UnityEngine.Random.Range(-_effect.PopSpread, _effect.PopSpread);
        _group.Pops.Add(new Pop(_placement, Quaternion.Euler(0f, _angle, 0f) * _direction, _time, UnityEngine.Random.Range(0.75f, 1.25f)));
        Count++;
    }

    /// <summary>이 모델의 재질과 단순한 메시를 미리 만든다. 처음 쓰러지는 순간 만드느라 끊기지 않게 로딩 때 부른다.</summary>
    public void Prepare(ForestModel _model)
    {
        if (_model != null)
        {
            GroupOf(_model);
        }
    }

    private Group GroupOf(ForestModel _model)
    {
        if (_groups.TryGetValue(_model, out Group _group))
        {
            return _group;
        }

        _group = new Group(_effect.PopDetailDistances.Count + 1)
        {
            Material = CloneOf(_model, " (Pop)"),
            FlashMaterial = CloneOf(_model, " (Flash)"),
            Meshes = MeshLodSplitter.Split(_model.Mesh),
        };
        Color _color = _effect.PopFlashColor;
        _group.FlashMaterial.SetColor(HIT_FLASH_ID, new Color(_color.r, _color.g, _color.b, _effect.PopFlashStrength));
        _groups.Add(_model, _group);
        return _group;
    }

    /// <summary>튀는 나무를 모두 그린다. _viewer는 보는 사람 자리(가까운 나무만 자세히 그린다).</summary>
    public void Draw(float _time, Vector3 _viewer)
    {
        if (Count == 0)
        {
            return;
        }

        foreach (KeyValuePair<ForestModel, Group> _entry in _groups)
        {
            Group _group = _entry.Value;
            if (_group.Pops.Count == 0)
            {
                continue;
            }

            Clear(_group.Normal);
            Clear(_group.Flash);
            int _popCount = _group.Pops.Count;
            Bounds _bounds = new(_group.Pops[0].Placement.Position, Vector3.zero);
            for (int _i = _group.Pops.Count - 1; _i >= 0; _i--)
            {
                Pop _pop = _group.Pops[_i];
                float _elapsed = _time - _pop.StartTime;
                if (_elapsed >= _effect.Duration)
                {
                    // 순서는 상관없으므로 끝 것을 옮겨 채운다.
                    _group.Pops[_i] = _group.Pops[^1];
                    _group.Pops.RemoveAt(_group.Pops.Count - 1);
                    Count--;
                    continue;
                }

                int _band = TreePopDetail.Band((_pop.Placement.Position - _viewer).sqrMagnitude, _effect.PopDetailDistances);
                (_elapsed < _effect.PopFlashSeconds ? _group.Flash : _group.Normal)[_band].Add(MatrixOf(_entry.Key, _pop, _elapsed / _effect.Duration));
                _bounds.Encapsulate(_pop.Placement.Position);
            }

            _bounds.Expand(30f);
            for (int _band = 0; _band < _group.Normal.Length; _band++)
            {
                Mesh _mesh = _group.Meshes[TreePopDetail.Lod(_band, _popCount, _effect.PopCrowdCount, _group.Meshes.Length)];
                DrawAll(_mesh, _group.Material, _group.Normal[_band], _bounds, _band == 0);
                DrawAll(_mesh, _group.FlashMaterial, _group.Flash[_band], _bounds, _band == 0);
            }
        }
    }

    private static Material CloneOf(ForestModel _model, string _suffix)
    {
        Material _clone = new(_model.Material) { name = _model.Material.name + _suffix };
        _clone.SetFloat(HIT_REACT_ID, 0f);
        return _clone;
    }

    private static void Clear(List<Matrix4x4>[] _lists)
    {
        foreach (List<Matrix4x4> _list in _lists)
        {
            _list.Clear();
        }
    }

    private Matrix4x4 MatrixOf(ForestModel _model, Pop _pop, float _t)
    {
        TreePopCurve.Pose _pose = TreePopCurve.Evaluate(_t, _effect.PopStretch, _effect.PopShrinkStart);
        Vector3 _pivot = Vector3.up * (_model.Height * _pop.Placement.Scale * PIVOT_RATIO);
        Vector3 _position = _pop.Placement.Position + _pivot
            + Vector3.up * (_pose.Height * _effect.PopHeight * _pop.Vary)
            + _pop.Direction * (_pose.Forward * _effect.PopDistance * _pop.Vary);
        // 날아가는 쪽으로 구르듯 돈다.
        Quaternion _spin = Quaternion.AngleAxis(_pose.Spin * _effect.PopSpinDegrees * _pop.Vary, Vector3.Cross(Vector3.up, _pop.Direction));
        return Matrix4x4.TRS(_position, _spin, _pose.Scale) * Matrix4x4.Translate(-_pivot)
            * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, _pop.Placement.Yaw, 0f), Vector3.one * _pop.Placement.Scale) * _model.Local;
    }

    private void DrawAll(Mesh _mesh, Material _material, List<Matrix4x4> _matrices, Bounds _bounds, bool _hasShadow)
    {
        RenderParams _params = new(_material)
        {
            worldBounds = _bounds,
            shadowCastingMode = _hasShadow ? ShadowCastingMode.On : ShadowCastingMode.Off,
            receiveShadows = true,
            layer = _layer,
        };
        for (int _start = 0; _start < _matrices.Count; _start += BATCH)
        {
            Graphics.RenderMeshInstanced(_params, _mesh, 0, _matrices, Mathf.Min(BATCH, _matrices.Count - _start), _start);
        }
    }

    public void Dispose()
    {
        foreach (Group _group in _groups.Values)
        {
            Object.Destroy(_group.Material);
            Object.Destroy(_group.FlashMaterial);
            // 0번은 나눠 쓰는 원본이라 두고, 여기서 만든 단순한 메시만 없앤다.
            for (int i = 1; i < _group.Meshes.Length; i++)
            {
                Object.Destroy(_group.Meshes[i]);
            }
        }

        _groups.Clear();
        Count = 0;
    }
}
