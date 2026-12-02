using UnityEngine;

// 한 대상에게 들어간 타격 한 번. 대미지 숫자 같은 연출이 받는다.
public readonly struct DamageHit
{
    public DamageHit(Vector3 _position, int _amount, bool _isCritical)
    {
        Position = _position;
        Amount = _amount;
        IsCritical = _isCritical;
    }

    // 맞은 대상의 위치(밑동)
    public Vector3 Position { get; }

    public int Amount { get; }

    public bool IsCritical { get; }
}
