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
    public void YawToMap_EastIsClockwise()
    {
        Assert.AreEqual(-90f, ForestMapCoords.YawToMap(90f), 0.001f);
    }
}
