using UnityEngine;

// 플레이어가 대상 하나에 준 피해와 그 타격으로 쓰러졌는지.
public readonly struct DamageHit
{
    public DamageHit(Vector3 _position, int _amount, bool _isCritical, bool _isFelled = false)
    {
        Position = _position;
        Amount = _amount;
        IsCritical = _isCritical;
        IsFelled = _isFelled;
    }

    // 맞은 대상의 위치(밑동)
    public Vector3 Position { get; }

    public int Amount { get; }

    public bool IsCritical { get; }

    // 이 타격으로 쓰러졌는지
    public bool IsFelled { get; }
}
