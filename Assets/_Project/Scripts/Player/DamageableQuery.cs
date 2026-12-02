using System.Collections.Generic;
using UnityEngine;

// 구 범위 안의 때릴 수 있는 대상(IDamageable)을 모은다. 결과 버퍼를 재사용해 매번 할당하지 않는다.
public sealed class DamageableQuery
{
    private const int INITIAL_BUFFER_SIZE = 32;

    private Collider[] _buffer = new Collider[INITIAL_BUFFER_SIZE];

    /// <summary>범위 안에서 지금 피해를 받을 수 있는 대상을 중복 없이 results에 담는다(results는 먼저 비운다).</summary>
    public void Collect(Vector3 _center, float _radius, List<IDamageable> _results)
    {
        _results.Clear();
        int _count = OverlapAll(_center, _radius);
        for (int i = 0; i < _count; i++)
        {
            if (_buffer[i].TryGetComponent(out IDamageable _target) && _target.CanTakeDamage && !_results.Contains(_target))
            {
                _results.Add(_target);
            }
        }
    }

    // 버퍼가 꽉 차면 범위 안 대상을 놓쳤을 수 있으므로 버퍼를 키워 다시 찾는다.
    private int OverlapAll(Vector3 _center, float _radius)
    {
        while (true)
        {
            int _count = Physics.OverlapSphereNonAlloc(_center, _radius, _buffer, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (_count < _buffer.Length)
            {
                return _count;
            }

            _buffer = new Collider[_buffer.Length * 2];
        }
    }
}
