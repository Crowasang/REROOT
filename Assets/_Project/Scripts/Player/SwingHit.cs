using UnityEngine;

// 휘두르기 한 번이 맞는 순간의 정보. 도끼 날리기·번개 같은 패시브 스킬이 받아서 발동한다.
public readonly struct SwingHit
{
    public SwingHit(Vector3 _origin, Vector3 _direction, Vector3 _attackPoint)
    {
        Origin = _origin;
        Direction = _direction;
        AttackPoint = _attackPoint;
    }

    // 플레이어 위치(발밑)
    public Vector3 Origin { get; }

    // 맞는 순간 바라보던 방향(바닥 평면, 길이 1)
    public Vector3 Direction { get; }

    // 타격 범위 중심
    public Vector3 AttackPoint { get; }
}
