using NUnit.Framework;
using UnityEngine;

// 숲 지도 좌표: 숲 칸 하나 = 지도 픽셀 하나, 표시는 0~1 지도 좌표(밖은 가장자리로 붙임), 북쪽이 위.
public class ForestMapCoordsTests
{
    // 가운데 (0,0), 칸 간격 2m, 한 변 10칸 = 20m
    private static readonly Bounds AREA = new(Vector3.zero, new Vector3(20f, 0f, 20f));
    private const float SPACING = 2f;

    [Test]
    public void SizeOf_CellsPerSide()
    {
        Assert.AreEqual(10, ForestMapCoords.SizeOf(AREA, SPACING));
    }

    [Test]
    public void PixelOf_BottomLeftCell_IsZero()
    {
        Assert.AreEqual(new Vector2Int(0, 0), ForestMapCoords.PixelOf(new Vector2(-9f, -9f), AREA, SPACING));
    }

    [Test]
    public void PixelOf_TopRightCell_IsLast()
    {
        Assert.AreEqual(new Vector2Int(9, 9), ForestMapCoords.PixelOf(new Vector2(9f, 9f), AREA, SPACING));
    }

    [Test]
    public void PixelOf_Outside_ClampedToEdge()
    {
        Assert.AreEqual(new Vector2Int(9, 0), ForestMapCoords.PixelOf(new Vector2(50f, -50f), AREA, SPACING));
    }

    [Test]
    public void NormalizedOf_Center_IsHalf()
    {
        Assert.AreEqual(new Vector2(0.5f, 0.5f), ForestMapCoords.NormalizedOf(Vector3.zero, AREA));
    }

    [Test]
    public void NormalizedOf_North_IsUp()
    {
        Assert.AreEqual(new Vector2(0.5f, 0.75f), ForestMapCoords.NormalizedOf(new Vector3(0f, 3f, 5f), AREA));
    }

    [Test]
    public void NormalizedOf_Outside_ClampedToEdge()
    {
        Assert.AreEqual(new Vector2(1f, 0f), ForestMapCoords.NormalizedOf(new Vector3(40f, 0f, -40f), AREA));
    }

    [Test]
    public void ViewOf_WholeForest_IsFullRect()
    {
        Rect _view = ForestMapCoords.ViewOf(Vector3.zero, 20f, 20f, AREA);

        Assert.AreEqual(0f, _view.xMin, 1e-4f);
        Assert.AreEqual(1f, _view.width, 1e-4f);
    }

    [Test]
    public void ViewOf_AutoSize_StaysOnForestCenter()
    {
        // 자동 크기(10m) 그대로면 내가 어디 있든 숲 가운데를 본다.
        Rect _view = ForestMapCoords.ViewOf(new Vector3(3f, 0f, 0f), 10f, 10f, AREA);

        Assert.AreEqual(new Vector2(0.5f, 0.5f), _view.center);
        Assert.AreEqual(0.5f, _view.width, 1e-4f);
    }

    [Test]
    public void ViewOf_ZoomedIn_MovesTowardMe()
    {
        // 자동 크기의 절반으로 당기면 나 쪽으로 절반 옮긴다.
        Rect _view = ForestMapCoords.ViewOf(new Vector3(4f, 0f, 0f), 5f, 10f, AREA);

        Assert.AreEqual(0.6f, _view.center.x, 1e-4f);
        Assert.AreEqual(0.25f, _view.width, 1e-4f);
    }

    [Test]
    public void ViewOf_NeverLeavesForest()
    {
        Rect _view = ForestMapCoords.ViewOf(new Vector3(10f, 0f, 10f), 5f, 20f, AREA);

        Assert.LessOrEqual(_view.xMax, 1.0001f);
        Assert.LessOrEqual(_view.yMax, 1.0001f);
    }

    [Test]
    public void ToView_InsideAndClampedOutside()
    {
        Rect _view = new(0.25f, 0.25f, 0.5f, 0.5f);

        Assert.AreEqual(new Vector2(0.5f, 0.5f), ForestMapCoords.ToView(new Vector2(0.5f, 0.5f), _view));
        Assert.AreEqual(new Vector2(1f, 0f), ForestMapCoords.ToView(new Vector2(0.9f, 0.1f), _view));
    }

    [Test]
    public void AutoViewSize_GrowsWithClearedRadius_AndClamps()
    {
        Assert.AreEqual(80f, ForestMapCoords.AutoViewSize(10f, 40f, 1.3f, 2500f), 1e-3f);
        Assert.AreEqual(260f, ForestMapCoords.AutoViewSize(100f, 40f, 1.3f, 2500f), 1e-3f);
        Assert.AreEqual(2500f, ForestMapCoords.AutoViewSize(1400f, 40f, 1.3f, 2500f), 1e-3f);
    }

    [Test]
    public void YawToMap_EastIsClockwise()
    {
        Assert.AreEqual(-90f, ForestMapCoords.YawToMap(90f), 0.001f);
    }
}
