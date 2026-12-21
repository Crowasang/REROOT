using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// 베인 나무가 튀어 오르며 도는 모습을 그린다. 나무마다 오브젝트를 만들지 않고 자리·방향·시작 시각만 기억해
/// 같은 모델끼리 한 번에(GPU 인스턴싱) 그리므로 수백 그루가 한꺼번에 튀어도 싸다. 맞는 순간은 번쩍이는 재질로 그린다.
/// </summary>
public sealed class TreePopRenderer : IDisposable
{
    // RenderMeshInstanced 한 번에 그릴 수 있는 최대 수보다 작게
    private const int BATCH = 500;
    // 도는 중심 높이(나무 키의 비율)
    private const float PIVOT_RATIO = 0.4f;
    private static readonly int HIT_FLASH_ID = Shader.PropertyToID("_HitFlash");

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
        public readonly List<Matrix4x4> Normal = new();
        public readonly List<Matrix4x4> Flash = new();
        public Material FlashMaterial;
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

        if (!_groups.TryGetValue(_model, out Group _group))
        {
            _group = new Group { FlashMaterial = new Material(_model.Material) { name = _model.Material.name + " (Flash)" } };
            Color _color = _effect.PopFlashColor;
            _group.FlashMaterial.SetColor(HIT_FLASH_ID, new Color(_color.r, _color.g, _color.b, _effect.PopFlashStrength));
            _groups.Add(_model, _group);
        }

        float _angle = UnityEngine.Random.Range(-_effect.PopSpread, _effect.PopSpread);
        _group.Pops.Add(new Pop(_placement, Quaternion.Euler(0f, _angle, 0f) * _direction, _time, UnityEngine.Random.Range(0.75f, 1.25f)));
        Count++;
    }

    public void Draw(float _time)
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

            _group.Normal.Clear();
            _group.Flash.Clear();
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

                (_elapsed < _effect.PopFlashSeconds ? _group.Flash : _group.Normal).Add(MatrixOf(_entry.Key, _pop, _elapsed / _effect.Duration));
                _bounds.Encapsulate(_pop.Placement.Position);
            }

            _bounds.Expand(30f);
            DrawAll(_entry.Key.Mesh, _entry.Key.Material, _group.Normal, _bounds);
            DrawAll(_entry.Key.Mesh, _group.FlashMaterial, _group.Flash, _bounds);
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

    private void DrawAll(Mesh _mesh, Material _material, List<Matrix4x4> _matrices, Bounds _bounds)
    {
        RenderParams _params = new(_material) { worldBounds = _bounds, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, layer = _layer };
        for (int _start = 0; _start < _matrices.Count; _start += BATCH)
        {
            Graphics.RenderMeshInstanced(_params, _mesh, 0, _matrices, Mathf.Min(BATCH, _matrices.Count - _start), _start);
        }
    }

    public void Dispose()
    {
        foreach (Group _group in _groups.Values)
        {
            Object.Destroy(_group.FlashMaterial);
        }

        _groups.Clear();
        Count = 0;
    }
}
