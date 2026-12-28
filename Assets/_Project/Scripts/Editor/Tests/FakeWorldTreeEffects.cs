using System.Collections.Generic;
using UnityEngine;

// 테스트용 세계수 잎·먼지. 부른 횟수만 적는다.
public sealed class FakeWorldTreeEffects : IWorldTreeEffects
{
    public readonly List<Vector3> Leaves = new();
    public int BaseDust;
    public int ImpactDust;

    public void DropLeaves(Vector3 _point) => Leaves.Add(_point);
    public void RaiseBaseDust(Vector3 _tree) => BaseDust++;
    public void RaiseImpactDust(Vector3 _tree, Vector3 _direction) => ImpactDust++;
}
