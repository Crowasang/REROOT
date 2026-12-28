using UnityEngine;

// 세계수 파티클: 칠 때 떨어지는 잎, 쓰러질 때 나는 먼지.
public interface IWorldTreeEffects
{
    /// <summary>_point 머리 위에서 잎이 흩날려 떨어진다.</summary>
    void DropLeaves(Vector3 _point);

    /// <summary>기울기 시작할 때 밑동 둘레에서 나는 먼지.</summary>
    void RaiseBaseDust(Vector3 _tree);

    /// <summary>땅에 부딪힐 때 쓰러진 쪽(_direction)을 따라 크게 퍼지는 먼지.</summary>
    void RaiseImpactDust(Vector3 _tree, Vector3 _direction);
}
