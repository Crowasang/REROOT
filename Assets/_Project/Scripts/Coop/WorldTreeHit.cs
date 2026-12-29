using UnityEngine;

// 세계수가 한 번 맞음(모든 화면에 온다): 맞은 자리, 지금까지 맞은 비율(0~1), 이번에 쓰러졌는지.
public readonly struct WorldTreeHit
{
    public WorldTreeHit(Vector3 _point, float _ratio, bool _isFelled)
    {
        Point = _point;
        Ratio = _ratio;
        IsFelled = _isFelled;
    }

    public Vector3 Point { get; }
    public float Ratio { get; }
    public bool IsFelled { get; }
}
