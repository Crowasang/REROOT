using NUnit.Framework;

// 마우스 휠로 카메라 거리를 바꾸는 계산. 휠을 위로(+) 굴리면 가까워지고, 정해진 범위를 넘지 않는다.
public class CameraZoomTests
{
    private const float STEP = 2f;
    private const float MIN = 17f;
    private const float MAX = 28f;

    [Test]
    public void ScrollUp_ZoomsIn()
    {
        Assert.AreEqual(20f, CameraZoom.NextDistance(22f, 120f, STEP, MIN, MAX));
    }

    [Test]
    public void ScrollDown_ZoomsOut()
    {
        Assert.AreEqual(24f, CameraZoom.NextDistance(22f, -120f, STEP, MIN, MAX));
    }

    [Test]
    public void ZoomIn_StopsAtMin()
    {
        // 처음 거리(가장 가까운 거리)보다 더 들어가지 않는다.
        Assert.AreEqual(MIN, CameraZoom.NextDistance(MIN, 120f, STEP, MIN, MAX));
        Assert.AreEqual(MIN, CameraZoom.NextDistance(18f, 120f, STEP, MIN, MAX));
    }

    [Test]
    public void ZoomOut_StopsAtMax()
    {
        Assert.AreEqual(MAX, CameraZoom.NextDistance(MAX, -120f, STEP, MIN, MAX));
        Assert.AreEqual(MAX, CameraZoom.NextDistance(27f, -120f, STEP, MIN, MAX));
    }

    [Test]
    public void NoScroll_NoChange()
    {
        Assert.AreEqual(22f, CameraZoom.NextDistance(22f, 0f, STEP, MIN, MAX));
    }

    [Test]
    public void BigScroll_StillOneStep()
    {
        // 휠 한 칸 값은 장치마다 달라서(120, 1 등) 크기와 상관없이 한 칸씩 움직인다.
        Assert.AreEqual(20f, CameraZoom.NextDistance(22f, 1f, STEP, MIN, MAX));
        Assert.AreEqual(20f, CameraZoom.NextDistance(22f, 480f, STEP, MIN, MAX));
    }
}
