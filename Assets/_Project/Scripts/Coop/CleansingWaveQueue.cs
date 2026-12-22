using System;
using System.Collections.Generic;
using UnityEngine;

// 정화의 물결·길을 여는 도끼가 이번 틱에 쓰러뜨릴 나무를 고른다(순수). 시작할 때 거리 순으로 줄 세우고,
// 고리가 지나간 나무를 가까운 것부터 틱당 상한만큼만 내준다. 넘친 것은 다음 틱에 나온다.
public sealed class CleansingWaveQueue
{
    private readonly List<(float Distance, int Index)> _trees = new();
    private int _next;

    public bool IsDone => _next >= _trees.Count;

    /// <summary>거리는 바닥(XZ) 기준이다.</summary>
    public void Begin(Vector3 _center, IReadOnlyList<int> _indices, Func<int, Vector3> _positionOf)
    {
        Begin(_indices, _index =>
        {
            Vector3 _offset = _positionOf(_index) - _center;
            _offset.y = 0f;
            return _offset.magnitude;
        });
    }

    /// <summary>거리를 직접 잰다(길을 여는 도끼는 길을 따라 잰다).</summary>
    public void Begin(IReadOnlyList<int> _indices, Func<int, float> _distanceOf)
    {
        Clear();
        for (int i = 0; i < _indices.Count; i++)
        {
            _trees.Add((_distanceOf(_indices[i]), _indices[i]));
        }

        _trees.Sort((_a, _b) => _a.Distance.CompareTo(_b.Distance));
    }

    /// <summary>지금 고리(반경 × 경과 비율) 안의 아직 안 꺼낸 나무를 담고 개수를 돌려준다. 결과는 먼저 비운다.</summary>
    public int Take(float _elapsed, float _radius, float _expandSeconds, int _maxPerTick, List<int> _results)
    {
        _results.Clear();
        float _progress = _expandSeconds > 0f ? Mathf.Clamp01(_elapsed / _expandSeconds) : 1f;
        // 다 퍼지면 반경에 살짝 걸친 나무(숲 질의는 칸 기준이라 넉넉하다)까지 모두 내준다.
        float _ring = _progress >= 1f ? float.MaxValue : _radius * _progress;
        while (_next < _trees.Count && _results.Count < _maxPerTick && _trees[_next].Distance <= _ring)
        {
            _results.Add(_trees[_next].Index);
            _next++;
        }

        return _results.Count;
    }

    public void Clear()
    {
        _trees.Clear();
        _next = 0;
    }
}
