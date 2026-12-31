using NUnit.Framework;
using UnityEngine;

// 1인칭 시점 각도: yaw는 0~360으로 감고, pitch는 마우스 위쪽이 위를 보도록 범위 안에서 자른다.
public class LookAnglesTests
{
    [Test]
    public void Pitch_ClampsAtMax() => Assert.AreEqual(-85f, LookAngles.Apply(new Vector2(0f, -80f), new Vector2(0f, 100f), 1f, -85f, 85f).y, 1e-4f);

    [Test]
    public void Yaw_Wraps() => Assert.AreEqual(10f, LookAngles.Apply(new Vector2(350f, 0f), new Vector2(20f, 0f), 1f, -85f, 85f).x, 1e-4f);

    [Test]
    public void MouseUp_LooksUp() => Assert.Less(LookAngles.Apply(Vector2.zero, new Vector2(0f, 10f), 1f, -85f, 85f).y, 0f);

    [Test]
    public void Inverted_MouseUp_LooksDown() => Assert.Greater(LookAngles.Apply(Vector2.zero, new Vector2(0f, 10f), 1f, -85f, 85f, true).y, 0f);

    [Test]
    public void Yaw_WrapsBelowZero() => Assert.AreEqual(350f, LookAngles.Apply(new Vector2(5f, 0f), new Vector2(-15f, 0f), 1f, -85f, 85f).x, 1e-4f);

    [Test]
    public void Sensitivity_Scales() => Assert.AreEqual(2f, LookAngles.Apply(Vector2.zero, new Vector2(20f, 0f), 0.1f, -85f, 85f).x, 1e-4f);
}
