using System.Collections.Generic;
using UnityEngine;

/// <summary>프리팹마다 ForestModel을 하나만 만들어 나눠 준다. 프리팹은 메시 하나·재질 하나다.</summary>
public sealed class ForestModels
{
    private readonly PurifyMaterials _purify;
    private readonly Dictionary<GameObject, ForestModel> _models = new();

    public ForestModels(PurifyMaterials _purify)
    {
        this._purify = _purify;
    }

    public ForestModel Get(TreeData _data)
    {
        return _data != null && _data.Prefab != null ? Get(_data.Prefab.gameObject) : null;
    }

    /// <summary>프리팹의 모델. 프리팹이 없거나 메시·재질이 없으면 null.</summary>
    public ForestModel Get(GameObject _prefab)
    {
        if (_prefab == null)
        {
            return null;
        }

        if (_models.TryGetValue(_prefab, out ForestModel _model))
        {
            return _model;
        }

        MeshFilter _filter = _prefab.GetComponentInChildren<MeshFilter>(true);
        MeshRenderer _renderer = _filter != null ? _filter.GetComponent<MeshRenderer>() : null;
        if (_renderer != null && _filter.sharedMesh != null && _renderer.sharedMaterial != null)
        {
            Material _material = _purify.Get(_renderer.sharedMaterial);
            _material.enableInstancing = true;
            _model = new ForestModel(_filter.sharedMesh, _material, _prefab.transform.worldToLocalMatrix * _filter.transform.localToWorldMatrix);
        }
        else
        {
            Debug.LogWarning($"[ForestModels] {_prefab.name} 프리팹에 메시·재질이 없어 그리지 않는다.", _prefab);
        }

        _models.Add(_prefab, _model);
        return _model;
    }
}
