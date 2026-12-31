using NUnit.Framework;
using UnityEngine;

public class RollingLogMeshTests
{
    // 어느 축으로 누운 모델이든 길이 1(X), 반지름 1, 가운데가 원점이 된다.
    [TestCase(4f, 1f, 1f)]
    [TestCase(1f, 4f, 1f)]
    [TestCase(1f, 1f, 4f)]
    public void Unit_AnyLongAxis_LiesAlongXWithUnitSize(float _x, float _y, float _z)
    {
        Bounds _bounds = new(new Vector3(3f, 2f, 1f), new Vector3(_x, _y, _z));
        Matrix4x4 _unit = RollingLogMesh.Unit(_bounds);

        Vector3 _min = _unit.MultiplyPoint3x4(_bounds.min);
        Vector3 _max = _unit.MultiplyPoint3x4(_bounds.max);
        Assert.AreEqual(1f, Mathf.Abs(_max.x - _min.x), 0.001f);
        Assert.AreEqual(2f, Mathf.Abs(_max.y - _min.y), 0.001f);
        Assert.AreEqual(2f, Mathf.Abs(_max.z - _min.z), 0.001f);
        Assert.AreEqual(0f, _unit.MultiplyPoint3x4(_bounds.center).magnitude, 0.001f);
    }
}
