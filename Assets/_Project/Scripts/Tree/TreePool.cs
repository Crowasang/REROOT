using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

// 길을 막는 나무 콜라이더 풀. 나무 종류(프리팹)마다 풀을 따로 두고, 프리팹의 캡슐 콜라이더만 베낀 빈 오브젝트를 쓴다.
// 모습은 ForestInstanceRenderer가 그리므로 렌더러는 만들지 않는다(렌더러가 켜지고 꺼지면 숲 전체 그리기 목록이 다시 만들어진다).
public sealed class TreePool
{
    private readonly Transform _root;
    private readonly int _defaultCapacity;
    private readonly int _maxSize;

    private readonly Dictionary<Trees, ObjectPool<CapsuleCollider>> _poolByPrefab = new();
    private readonly Dictionary<CapsuleCollider, ObjectPool<CapsuleCollider>> _poolByInstance = new();

    public TreePool(Transform _root, int _defaultCapacity, int _maxSize)
    {
        this._root = _root;
        this._defaultCapacity = _defaultCapacity;
        this._maxSize = _maxSize;
    }

    /// <summary>이 나무 모양의 길 막는 콜라이더를 꺼낸다. 프리팹에 캡슐이 없으면 null.</summary>
    public CapsuleCollider Get(Trees _prefab)
    {
        return _prefab.TryGetComponent(out CapsuleCollider _source) ? GetPool(_prefab, _source).Get() : null;
    }

    public void Release(CapsuleCollider _collider)
    {
        _poolByInstance[_collider].Release(_collider);
    }

    private ObjectPool<CapsuleCollider> GetPool(Trees _prefab, CapsuleCollider _source)
    {
        if (_poolByPrefab.TryGetValue(_prefab, out ObjectPool<CapsuleCollider> _pool))
        {
            return _pool;
        }

        _pool = new ObjectPool<CapsuleCollider>(
            createFunc: () => Create(_source, _pool),
            actionOnGet: _collider => _collider.enabled = true,
            actionOnRelease: _collider => _collider.enabled = false,
            actionOnDestroy: _collider =>
            {
                _poolByInstance.Remove(_collider);
                Object.Destroy(_collider.gameObject);
            },
            defaultCapacity: _defaultCapacity,
            maxSize: _maxSize);

        _poolByPrefab.Add(_prefab, _pool);
        return _pool;
    }

    private CapsuleCollider Create(CapsuleCollider _source, ObjectPool<CapsuleCollider> _pool)
    {
        GameObject _object = new("TreeCollider") { layer = _source.gameObject.layer };
        _object.transform.SetParent(_root, false);
        CapsuleCollider _collider = _object.AddComponent<CapsuleCollider>();
        _collider.center = _source.center;
        _collider.radius = _source.radius;
        _collider.height = _source.height;
        _collider.direction = _source.direction;
        _collider.sharedMaterial = _source.sharedMaterial;
        _poolByInstance.Add(_collider, _pool);
        return _collider;
    }
}
