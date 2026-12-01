using NUnit.Framework;
using UnityEngine;

// 마우스 조준: 화면의 마우스 광선이 캐릭터 높이의 수평면과 만나는 점을 향한다.
public class MouseAimTests
{
    private static void AssertDirection(Vector3 _expected, Vector3 _actual)
    {
        Assert.Less(Vector3.Distance(_expected, _actual), 0.001f, $"기대 {_expected}, 실제 {_actual}");
    }

    [Test]
    public void RayDown_FacesHitPoint()
    {
        // 위에서 (3, 0, 0) 지점을 내려다보는 광선
        Ray _ray = new(new Vector3(3f, 10f, 0f), Vector3.down);

        Vector3 _result = MouseAim.Direction(_ray, Vector3.zero, Vector3.forward);

        AssertDirection(Vector3.right, _result);
    }

    [Test]
    public void SlantedRay_UsesPlaneAtCharacterHeight()
    {
        // 캐릭터 높이 1의 평면에서 (0, 1, -2)를 지나도록 기울어진 광선
        Vector3 _hit = new(0f, 1f, -2f);
        Ray _ray = new(_hit + new Vector3(0f, 5f, -5f), new Vector3(0f, -1f, 1f));

        Vector3 _result = MouseAim.Direction(_ray, new Vector3(0f, 1f, 0f), Vector3.forward);

        AssertDirection(Vector3.back, _result);
    }

    [Test]
    public void ParallelRay_KeepsFallback()
    {
        Ray _ray = new(new Vector3(0f, 5f, 0f), Vector3.right);

        Vector3 _result = MouseAim.Direction(_ray, Vector3.zero, Vector3.forward);

        AssertDirection(Vector3.forward, _result);
    }

    [Test]
    public void RayPointingAway_KeepsFallback()
    {
        // 평면 반대쪽(위)으로 향하는 광선은 바닥과 만나지 않는다.
        Ray _ray = new(new Vector3(0f, 5f, 0f), Vector3.up);

        Vector3 _result = MouseAim.Direction(_ray, Vector3.zero, Vector3.left);

        AssertDirection(Vector3.left, _result);
    }

    [Test]
    public void HitOnCharacter_KeepsFallback()
    {
        Ray _ray = new(new Vector3(0f, 10f, 0f), Vector3.down);

        Vector3 _result = MouseAim.Direction(_ray, Vector3.zero, Vector3.back);

        AssertDirection(Vector3.back, _result);
    }
}
