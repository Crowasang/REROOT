using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 숲 재질을 정화 셰이더(`REROOT/Purify`)로 그리는 실행 중 복제본. 원본 재질(Art/Varco, 깃 밖)은 고치지 않는다.
/// 원본마다 복제본 하나라 가까운 나무(오브젝트)와 먼 나무(인스턴싱)가 같은 재질을 쓴다.
/// </summary>
public sealed class PurifyMaterials : IDisposable
{
    private const string PURIFY_SHADER = "REROOT/Purify";
    // 같은 프로퍼티 이름을 쓰는 URP Lit만 바꾼다. 다른 셰이더는 값이 옮겨지지 않아 그대로 둔다.
    private const string LIT_SHADER = "Universal Render Pipeline/Lit";

    private readonly Shader _shader;
    private readonly Dictionary<Material, Material> _clones = new();

    public PurifyMaterials()
    {
        _shader = Shader.Find(PURIFY_SHADER);
    }

    /// <summary>원본의 정화 복제본. 원본이 없으면 null, 바꿀 수 없는 셰이더면 원본 그대로.</summary>
    public Material Get(Material _source)
    {
        if (_source == null) return null;
        if (_shader == null || _source.shader == null || _source.shader.name != LIT_SHADER) return _source;
        if (_clones.TryGetValue(_source, out Material _clone)) return _clone;

        _clone = new Material(_source) { name = _source.name + " (Purify)", shader = _shader, enableInstancing = true };
        // 셰이더를 바꾸면 렌더 순서가 셰이더 기본값으로 돌아가므로 원본 값을 다시 넣는다(잎 알파 컷 등).
        _clone.renderQueue = _source.renderQueue;
        _clones.Add(_source, _clone);
        return _clone;
    }

    /// <summary>오브젝트와 자식의 모든 렌더러 재질을 정화 복제본으로 바꾼다.</summary>
    public void Apply(GameObject _root)
    {
        if (_root == null) return;
        foreach (Renderer _renderer in _root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] _materials = _renderer.sharedMaterials;
            for (int _i = 0; _i < _materials.Length; _i++)
            {
                _materials[_i] = Get(_materials[_i]);
            }
            _renderer.sharedMaterials = _materials;
        }
    }

    public void Dispose()
    {
        foreach (Material _clone in _clones.Values)
        {
            if (_clone == null) continue;
            if (Application.isPlaying) Object.Destroy(_clone);
            else Object.DestroyImmediate(_clone);
        }
        _clones.Clear();
    }
}
