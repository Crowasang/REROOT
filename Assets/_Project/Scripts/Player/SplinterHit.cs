using UnityEngine;

// 파편 한 번 친 결과: 쓰러졌는지와 그 나무 자리(쓰러졌으면 다음 파도가 여기서 퍼진다).
public readonly struct SplinterHit
{
    public readonly bool IsFelled;
    public readonly Vector3 Position;

    public SplinterHit(bool _isFelled, Vector3 _position)
    {
        IsFelled = _isFelled;
        Position = _position;
    }
}
