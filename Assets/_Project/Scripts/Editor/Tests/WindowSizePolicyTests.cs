using NUnit.Framework;
using UnityEngine;

// 창 모드로 바꿀 때의 창 크기: 모니터보다 작고 16:9다.
public class WindowSizePolicyTests
{
    [TestCase(1920, 1080, 1440, 810)]
    [TestCase(2560, 1440, 1920, 1080)]
    [TestCase(3440, 1440, 1920, 1080)]
    [TestCase(1080, 1920, 810, 455)]
    public void Window_FitsInsideDisplay(int _width, int _height, int _expectedWidth, int _expectedHeight)
        => Assert.AreEqual(new Vector2Int(_expectedWidth, _expectedHeight), WindowSizePolicy.Size(_width, _height));
}
