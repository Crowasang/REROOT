using UnityEngine;

// 숲의 나무 한 그루가 맞은 결과. 번호로 말하므로 나무 오브젝트가 없어도(멀리 있어도) 알릴 수 있다.
// Index가 -1이면 무시된 타격(없는 자리이거나 이미 쓰러진 나무)이다.
public readonly struct ForestHit
{
    public int Index { get; }
    public Vector3 Position { get; }
    public int Damage { get; }
    public bool IsCritical { get; }
    public bool IsFelled { get; }

    public bool IsValid => Index >= 0;

    public static ForestHit Ignored => new(-1, Vector3.zero, 0, false, false);

    public ForestHit(int _index, Vector3 _position, int _damage, bool _isCritical, bool _isFelled)
    {
        Index = _index;
        Position = _position;
        Damage = _damage;
        IsCritical = _isCritical;
        IsFelled = _isFelled;
    }
}
