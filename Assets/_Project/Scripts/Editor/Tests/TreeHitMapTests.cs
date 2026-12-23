using NUnit.Framework;
using UnityEngine;

// 맞은 나무 지도: 나무마다 자기 픽셀이 있어야 옆 나무가 같이 번쩍이지 않는다.
public class TreeHitMapTests
{
    private const float SPACING = 2.5f;

    [Test]
    public void PixelOf_흩어진_나무도_자기_칸을_벗어나지_않는다()
    {
        Vector3 _center = new(10f * SPACING, 0f, -7f * SPACING);
        int _pixel = TreeHitMap.PixelOf(_center, SPACING);

        Assert.AreEqual(_pixel, TreeHitMap.PixelOf(_center + new Vector3(0.75f, 0f, -0.75f), SPACING));
        Assert.AreNotEqual(_pixel, TreeHitMap.PixelOf(_center + new Vector3(SPACING, 0f, 0f), SPACING));
        Assert.AreNotEqual(_pixel, TreeHitMap.PixelOf(_center + new Vector3(0f, 0f, SPACING), SPACING));
    }

    [Test]
    public void PixelOf_음수_자리도_지도_안이다()
    {
        int _pixel = TreeHitMap.PixelOf(new Vector3(-1000f, 0f, -3f), SPACING);

        Assert.GreaterOrEqual(_pixel, 0);
        Assert.Less(_pixel, TreeHitMap.SIZE * TreeHitMap.SIZE);
    }

    // 실제 숲의 이웃 나무들이 서로 다른 픽셀을 쓰는지(흩어짐이 칸을 넘지 않는지)
    [Test]
    public void PixelOf_숲의_이웃_나무는_모두_다른_픽셀이다()
    {
        ForestGrid _grid = new(40000, SPACING, 20, 14f, Vector2.zero);
        System.Collections.Generic.List<int> _slots = new();
        _grid.QuerySlots(new Vector3(60f, 0f, 60f), 40f, _slots);
        System.Collections.Generic.HashSet<int> _pixels = new();
        foreach (int _slot in _slots)
        {
            TreePlacement _placement = ForestPlacement.Place(_grid, 7, _slot, 0.6f, 2.5f, 0.2f, 0f, 0f);
            Assert.IsTrue(_pixels.Add(TreeHitMap.PixelOf(_placement.Position, SPACING)), $"겹친 자리 {_slot}");
        }

        Assert.Greater(_slots.Count, 100);
    }
}
