using UnityEngine;

// 한 그루의 배치(위치·방향·크기·종류). ForestPlacement가 seed와 자리 번호로 계산한다.
public readonly struct TreePlacement
{
    public Vector3 Position { get; }
    public float Yaw { get; }
    public float Scale { get; }
    public bool IsSecondary { get; }

    public TreePlacement(Vector3 _position, float _yaw, float _scale, bool _isSecondary)
    {
        Position = _position;
        Yaw = _yaw;
        Scale = _scale;
        IsSecondary = _isSecondary;
    }
}
