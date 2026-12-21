using System.Collections.Generic;
using UnityEngine.Pool;

/// <summary>풀을 미리 채운다. 처음 쓰는 순간 한꺼번에 만드느라 화면이 멈칫하지 않게 로딩 때 부른다.</summary>
public static class PoolWarmup
{
    public static void Warm<T>(this ObjectPool<T> _pool, int _count) where T : class
    {
        List<T> _items = new(_count);
        for (int _i = 0; _i < _count; _i++)
        {
            _items.Add(_pool.Get());
        }

        foreach (T _item in _items)
        {
            _pool.Release(_item);
        }
    }
}
