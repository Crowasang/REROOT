using System;
using System.Collections.Generic;
using UnityEngine;

// 파편 연쇄(순수). 파도 0은 시작 자리 둘레 나무를 치고, 그 파도에서 쓰러진 나무 자리들이 다음 파도의 시작이 된다(_extraWaves번까지).
// 한 연쇄 안에서 같은 나무는 한 번만 치고, 친 횟수가 _maxHits에 닿으면 멈춘다(서버 한 프레임 일을 묶어 둔다).
public static class SplinterChain
{
    /// <summary>연쇄를 돌리고 친 횟수를 돌려준다. _query는 자리 둘레 칠 수 있는 나무 번호를 채우고, _hit은 한 그루를 친다.</summary>
    public static int Run(IReadOnlyList<Vector3> _start, int _extraWaves, int _maxHits,
        Action<Vector3, List<int>> _query, Func<int, SplinterHit> _hit)
    {
        if (_start == null || _start.Count == 0 || _maxHits <= 0)
        {
            return 0;
        }

        HashSet<int> _visited = new();
        List<int> _found = new();
        List<Vector3> _current = new(_start);
        List<Vector3> _next = new();
        int _hits = 0;
        for (int _wave = 0; _wave <= Math.Max(0, _extraWaves) && _current.Count > 0; _wave++)
        {
            _next.Clear();
            foreach (Vector3 _center in _current)
            {
                _query(_center, _found);
                foreach (int _index in _found)
                {
                    if (!_visited.Add(_index))
                    {
                        continue;
                    }

                    SplinterHit _result = _hit(_index);
                    _hits++;
                    if (_result.IsFelled)
                    {
                        _next.Add(_result.Position);
                    }

                    if (_hits >= _maxHits)
                    {
                        return _hits;
                    }
                }
            }

            (_current, _next) = (_next, _current);
        }

        return _hits;
    }
}
