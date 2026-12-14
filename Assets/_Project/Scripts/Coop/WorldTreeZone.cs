using UnityEngine;

// 세계수 구역(순수 계산): 세계수에서 수평 거리가 안개 반지름 안이면 구역 안. 구역 안에서는 강화·스킬 없이 기본 도끼로 친다.
public static class WorldTreeZone
{
    public static bool IsInside(Vector3 _player, Vector3 _tree, float _mistRadius)
    {
        float _dx = _player.x - _tree.x;
        float _dz = _player.z - _tree.z;
        return _dx * _dx + _dz * _dz < _mistRadius * _mistRadius;
    }

    /// <summary>강화 없는 구역인지: 숲을 다 벤 뒤(Cleared·Ended)에만. 원이 북쪽 벽 앞 숲 쪽으로 조금 들어오므로 베는 중에는 켜지 않는다.</summary>
    public static bool IsPlain(Vector3 _player, Vector3 _tree, float _mistRadius, CoopRunState _state)
    {
        bool _isCleared = _state == CoopRunState.Cleared || _state == CoopRunState.Ended;
        return _isCleared && IsInside(_player, _tree, _mistRadius);
    }

    /// <summary>도끼 타격점이 세계수의 빛나는 표시(중심에서 반지름 안)에 닿았는지</summary>
    public static bool HitsMark(Vector3 _attackPoint, Vector3 _mark, float _reach)
    {
        return (_attackPoint - _mark).sqrMagnitude <= _reach * _reach;
    }
}
