using System.Collections.Generic;
using UnityEngine;

// 보는 위치 근처에 오브젝트로 꺼내 둘 나무(서 있는 것만)를 고른다. TreeSpawner가 쓰는 순수 계산.
public static class NearSet
{
    private static readonly List<int> SLOT_BUFFER = new(1024);

    /// <summary>반지름 안(칸 기준)의 서 있는 나무 번호를 results에 담는다. results는 먼저 비운다.</summary>
    public static void Compute(ForestGrid _grid, ForestState _state, Vector3 _viewer, float _radius, HashSet<int> _results)
    {
        _results.Clear();
        _grid.QuerySlots(_viewer, _radius, SLOT_BUFFER);
        foreach (int _slot in SLOT_BUFFER)
        {
            if (!_state.IsFelled(_slot))
            {
                _results.Add(_slot);
            }
        }

        SLOT_BUFFER.Clear();
    }
}
