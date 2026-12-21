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
    // 오염 단계(0 = 오염되지 않음). 생김새만 바꾼다(Forest.PlacementOf가 거리로 정한다).
    public int Corruption { get; }

    public TreePlacement(Vector3 _position, float _yaw, float _scale, bool _isSecondary, bool _isRelic = false, int _corruption = 0)
    {
        Position = _position;
        Yaw = _yaw;
        Scale = _scale;
        IsSecondary = _isSecondary;
        IsRelic = _isRelic;
        Corruption = _corruption;
    }

    /// <summary>자리는 그대로 두고 유물 나무로 표시한 배치.</summary>
    public TreePlacement AsRelic()
    {
        return new TreePlacement(Position, Yaw, Scale, IsSecondary, true, Corruption);
    }

    /// <summary>자리는 그대로 두고 오염 단계를 표시한 배치.</summary>
    public TreePlacement WithCorruption(int _corruption)
    {
        return new TreePlacement(Position, Yaw, Scale, IsSecondary, IsRelic, _corruption);
    }
}
