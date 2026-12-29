using System;
using System.Collections.Generic;
using UnityEngine;

// 정화의 물결·길을 여는 도끼가 이번 틱에 쓰러뜨릴 나무를 고른다(순수). 시작할 때 거리 순(1m 칸)으로 줄 세우고,
// 고리가 지나간 나무를 가까운 것부터 틱당 상한만큼만 내준다. 넘친 것은 다음 틱에 나온다.
public sealed class CleansingWaveQueue
{
    // 1m 칸마다 몇 그루인지 세어 자리를 바로 찾는다(물결은 한 번에 7천 그루가 넘어, 비교하며 정렬하면 그 프레임이 튄다).
    // 같은 칸 안의 순서는 정하지 않는다.
    private readonly List<int> _starts = new();
    private float[] _rawDistances;
    private float[] _distances;
    private int[] _indices;
    private int _count;
    private int _next;

    /// <summary>_capacity그루까지는 쓰는 순간 메모리를 새로 잡지 않는다.</summary>
    public CleansingWaveQueue(int _capacity = 0)
    {
        _rawDistances = new float[_capacity];
        _distances = new float[_capacity];
        _indices = new int[_capacity];
    }

    public bool IsDone => _next >= _count;

    /// <summary>거리는 바닥(XZ) 기준이다.</summary>
    public void Begin(Vector3 _center, IReadOnlyList<int> _slots, Func<int, Vector3> _positionOf)
    {
        Begin(_slots, _index =>
        {
            Vector3 _offset = _positionOf(_index) - _center;
            _offset.y = 0f;
            return _offset.magnitude;
        });
    }

    /// <summary>거리를 직접 잰다(길을 여는 도끼는 길을 따라 잰다).</summary>
    public void Begin(IReadOnlyList<int> _slots, Func<int, float> _distanceOf)
    {
        Clear();
        _count = _slots.Count;
        if (_distances.Length < _count)
        {
            _rawDistances = new float[_count];
            _distances = new float[_count];
            _indices = new int[_count];
        }

        _starts.Clear();
        for (int i = 0; i < _count; i++)
        {
            _rawDistances[i] = _distanceOf(_slots[i]);
            int _bucket = BucketOf(_rawDistances[i]);
            while (_starts.Count <= _bucket)
            {
                _starts.Add(0);
            }

            _starts[_bucket]++;
        }

        // 칸별 개수를 칸의 첫 자리로 바꾼다.
        int _start = 0;
        for (int i = 0; i < _starts.Count; i++)
        {
            int _inBucket = _starts[i];
            _starts[i] = _start;
            _start += _inBucket;
        }

        for (int i = 0; i < _count; i++)
        {
            int _bucket = BucketOf(_rawDistances[i]);
            int _place = _starts[_bucket]++;
            _distances[_place] = _rawDistances[i];
            _indices[_place] = _slots[i];
        }
    }

    private static int BucketOf(float _distance)
    {
        return Mathf.Max(0, (int)_distance);
    }

    /// <summary>지금 고리(반경 × 경과 비율) 안의 아직 안 꺼낸 나무를 담고 개수를 돌려준다. 결과는 먼저 비운다.</summary>
    public int Take(float _elapsed, float _radius, float _expandSeconds, int _maxPerTick, List<int> _results)
    {
        _results.Clear();
        float _progress = _expandSeconds > 0f ? Mathf.Clamp01(_elapsed / _expandSeconds) : 1f;
        // 다 퍼지면 반경에 살짝 걸친 나무(숲 질의는 칸 기준이라 넉넉하다)까지 모두 내준다.
        float _ring = _progress >= 1f ? float.MaxValue : _radius * _progress;
        while (_next < _count && _results.Count < _maxPerTick && _distances[_next] <= _ring)
        {
            _results.Add(_indices[_next]);
            _next++;
        }

        return _results.Count;
    }

    public void Clear()
    {
        _count = 0;
        _next = 0;
    }
}
