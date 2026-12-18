using UnityEngine;

// 한 그루의 배치(위치·방향·크기·종류). ForestPlacement가 seed와 자리 번호로 계산한다.
public readonly struct TreePlacement
{
    public Vector3 Position { get; }
    public float Yaw { get; }
    public float Scale { get; }
    public bool IsSecondary { get; }
    // 유물 자리면 종류가 숲 나무 대신 유물 나무다(Forest.PlacementOf가 표시한다).
    public bool IsRelic { get; }

    public TreePlacement(Vector3 _position, float _yaw, float _scale, bool _isSecondary, bool _isRelic = false)
    {
        Position = _position;
        Yaw = _yaw;
        Scale = _scale;
        IsSecondary = _isSecondary;
        IsRelic = _isRelic;
    }

    /// <summary>자리는 그대로 두고 유물 나무로 표시한 배치.</summary>
    public TreePlacement AsRelic()
    {
        return new TreePlacement(Position, Yaw, Scale, IsSecondary, true);
    }
}
