using System.Collections.Generic;
using UnityEngine;

// 서버에서 한 번 휘두른 결과. 휘두르기 판정 뒤 스킬(ISwingSkill)들이 이걸 받아 이어서 돈다.
public readonly struct SwingContext
{
    public SwingContext(ulong _ownerClientId, Vector3 _eye, Vector3 _forward, Vector3 _attackPoint, int _damage, float _critChance, float _critMultiplier, IReadOnlyList<Vector3> _felledPositions)
    {
        OwnerClientId = _ownerClientId;
        Eye = _eye;
        Forward = _forward;
        AttackPoint = _attackPoint;
        Damage = _damage;
        CritChance = _critChance;
        CritMultiplier = _critMultiplier;
        FelledPositions = _felledPositions;
    }

    // 휘두른 플레이어의 주인
    public ulong OwnerClientId { get; }

    public Vector3 Eye { get; }

    // 길이 1인 바라보는 방향
    public Vector3 Forward { get; }

    public Vector3 AttackPoint { get; }

    // 인원 보정까지 끝난 한 번 피해(치명타 전)
    public int Damage { get; }

    public float CritChance { get; }

    public float CritMultiplier { get; }

    // 이번 휘두르기로 쓰러진 나무 자리(밑동). 다음 휘두르기에서 다시 쓰이므로 들고 있지 않는다.
    public IReadOnlyList<Vector3> FelledPositions { get; }
}
