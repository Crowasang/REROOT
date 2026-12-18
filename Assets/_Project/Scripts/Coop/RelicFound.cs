using UnityEngine;

// 유물 나무 하나를 찾은 순간(모든 화면). IsFirst = 이번으로 찾은 유물이 1개가 됨(첫 유물 안내용).
public readonly struct RelicFound
{
    public int Index { get; }
    public int Seeds { get; }
    public Vector3 Position { get; }
    public bool IsFirst { get; }

    public RelicFound(int _index, int _seeds, Vector3 _position, bool _isFirst)
    {
        Index = _index;
        Seeds = _seeds;
        Position = _position;
        IsFirst = _isFirst;
    }
}
