using System.Collections.Generic;
using UnityEngine;

// 서버 전용. 일꾼이 벨 나무를 찾아 예약한다. 처음 반지름에서 못 찾으면 두 배씩 넓힌다(숲은 가운데부터 비어 간다).
public sealed class CrewTreeFinder
{
    private readonly IForest _forest;
    private readonly ICrewRoster _roster;
    private readonly CrewSettings _settings;
    private readonly List<int> _buffer = new();

    public CrewTreeFinder(IForest _forest, ICrewRoster _roster, CrewSettings _settings)
    {
        this._forest = _forest;
        this._roster = _roster;
        this._settings = _settings;
    }

    /// <summary>_from에서 가장 가까운, 서 있고 예약 안 된 나무를 찾아 예약한다. 없으면 false.</summary>
    public bool TryAssign(Vector3 _from, out int _index)
    {
        _index = -1;
        for (float _radius = _settings.SearchStartRadius; ; _radius *= 2f)
        {
            float _clamped = Mathf.Min(_radius, _settings.MaxSearchRadius);
            _buffer.Clear();
            _forest.QueryStanding(_from, _clamped, _buffer);
            // 유물 나무는 플레이어가 찾는 순간을 맞이하게 일꾼은 고르지 않는다.
            _buffer.RemoveAll(_forest.IsRelic);
            if (CrewTargetPicker.TryPick(_from, _buffer, i => _forest.PlacementOf(i).Position, _roster.Reserved, out _index)
                && _roster.TryReserve(_index))
            {
                return true;
            }

            if (_clamped >= _settings.MaxSearchRadius)
            {
                return false;
            }
        }
    }
}
