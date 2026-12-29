using UnityEngine;

// 유물 나무 하나를 찾은 순간(모든 화면).
public readonly struct RelicFound
{
    public int Index { get; }
    public int Seeds { get; }
    public Vector3 Position { get; }

    public RelicFound(int _index, int _seeds, Vector3 _position)
    {
        Index = _index;
        Seeds = _seeds;
        Position = _position;
    }
}
