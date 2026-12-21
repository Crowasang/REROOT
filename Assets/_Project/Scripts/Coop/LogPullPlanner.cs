using System.Collections.Generic;
using UnityEngine;

// 통나무 빨려 들어오기 계산(순수). 최근 쓰러진 자리를 기억해 두었다가, 가방이 늘면 가까운 순서로 최대 N개를 고르고
// 더 많으면 개수 대신 크기를 키운다. 고른 기간의 기록은 지워 같은 자리를 다시 쓰지 않는다.
public sealed class LogPullPlanner
{
    private readonly int _maxLogs;
    private readonly int _maxRecorded;
    private readonly float _recentSeconds;
    private readonly float _extraScalePerLog;
    private readonly float _maxScale;
    private readonly List<(Vector3 Position, float Time)> _records = new();
    private readonly List<Vector3> _recent = new();

    public LogPullPlanner(int _maxLogs, int _maxRecorded, float _recentSeconds, float _extraScalePerLog, float _maxScale)
    {
        this._maxLogs = Mathf.Max(1, _maxLogs);
        this._maxRecorded = Mathf.Max(1, _maxRecorded);
        this._recentSeconds = _recentSeconds;
        this._extraScalePerLog = _extraScalePerLog;
        this._maxScale = Mathf.Max(1f, _maxScale);
    }

    /// <summary>쓰러진 자리를 기록한다. 넘치면 가장 오래된 것을 버린다.</summary>
    public void RecordFelled(Vector3 _position, float _time)
    {
        if (_records.Count >= _maxRecorded)
        {
            _records.RemoveAt(0);
        }

        _records.Add((_position, _time));
    }

    /// <summary>최근 기록 중 가까운 순서로 최대 개수를 담고, 담은 개수를 돌려준다. 최근 기록은 모두 지운다.</summary>
    public int Take(Vector3 _player, float _now, List<Vector3> _results, out float _scale)
    {
        _results.Clear();
        _recent.Clear();
        float _from = _now - _recentSeconds;
        for (int i = _records.Count - 1; i >= 0; i--)
        {
            if (_records[i].Time >= _from)
            {
                _recent.Add(_records[i].Position);
            }

            // 기간 안 기록은 쓰고, 지난 기록은 더 쓸 일이 없어 모두 지운다.
            _records.RemoveAt(i);
        }

        _recent.Sort((_a, _b) => (_a - _player).sqrMagnitude.CompareTo((_b - _player).sqrMagnitude));
        int _count = Mathf.Min(_maxLogs, _recent.Count);
        for (int i = 0; i < _count; i++)
        {
            _results.Add(_recent[i]);
        }

        int _extra = _recent.Count - _maxLogs;
        _scale = _extra > 0 ? Mathf.Min(_maxScale, 1f + _extra * _extraScalePerLog) : 1f;
        return _count;
    }
}
