using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 먼 나무·땅 소품을 그리는 렌더러 풀. 오브젝트에는 위치와 렌더러만 있고 메시·재질은 ForestModel을 함께 쓴다.
/// 렌더러로 두면 GPU Resident Drawer가 한 그루씩 화면 밖(프러스텀)·가려짐(오클루전)을 빼고, 거리에 맞는 메시 LOD로 묶어 그린다.
/// 모델마다 풀을 따로 두어 다시 쓸 때는 위치만 바꾼다. 끌 때는 렌더러만 끈다(오브젝트를 껐다 켜는 것보다 싸다).
/// </summary>
public sealed class ForestRendererPool
{
    private readonly Transform _root;
    private readonly int _layer;
    private readonly Dictionary<ForestModel, Stack<MeshRenderer>> _spares = new();

    public ForestRendererPool(Transform _root, int _layer)
    {
        this._root = _root;
        this._layer = _layer;
    }

    /// <summary>matrix = 배치 × ForestModel.Local. 그림자와 LOD 치우침은 모델마다 늘 같은 값을 넘긴다(처음 만들 때만 쓴다).</summary>
    public MeshRenderer Get(ForestModel _model, Matrix4x4 _matrix, bool _castShadows, float _lodBias)
    {
        MeshRenderer _renderer = _spares.TryGetValue(_model, out Stack<MeshRenderer> _stack) && _stack.Count > 0 ? _stack.Pop() : Create(_model, _castShadows, _lodBias);
        Transform _transform = _renderer.transform;
        _transform.SetPositionAndRotation(_matrix.GetPosition(), _matrix.rotation);
        _transform.localScale = _matrix.lossyScale;
        _renderer.enabled = true;
        return _renderer;
    }

    public void Release(ForestModel _model, MeshRenderer _renderer)
    {
        _renderer.enabled = false;
        if (!_spares.TryGetValue(_model, out Stack<MeshRenderer> _stack))
        {
            _stack = new Stack<MeshRenderer>();
            _spares.Add(_model, _stack);
        }

        _stack.Push(_renderer);
    }

    private MeshRenderer Create(ForestModel _model, bool _castShadows, float _lodBias)
    {
        // 수천 개라 에디터 계층 창에는 숨긴다.
        GameObject _object = new("ForestInstance") { layer = _layer, hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave };
        _object.transform.SetParent(_root, false);
        _object.AddComponent<MeshFilter>().sharedMesh = _model.Mesh;
        MeshRenderer _renderer = _object.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = _model.Material;
        _renderer.shadowCastingMode = _castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        _renderer.meshLodSelectionBias = _lodBias;
        return _renderer;
    }
}
