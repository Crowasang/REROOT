using UnityEngine;

// 황금 통나무가 나온 나무 자리와 받은 골드
public readonly struct GoldenLogHit
{
    public GoldenLogHit(Vector3 _position, long _gold)
    {
        Position = _position;
        Gold = _gold;
    }

    public Vector3 Position { get; }

    public long Gold { get; }
}
