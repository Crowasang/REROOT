using NUnit.Framework;
using UnityEngine;

// 한 스테이지의 나무 2종을 자리마다 고르는 계산.
// 플레이어가 시작하는 가운데는 첫 번째(쉬운) 나무, 바깥 테두리로 갈수록 두 번째(단단한) 나무가 나와야 한다.
public class StageTreePickerTests
{
    private const float BORDER_WOBBLE = 2f;
    private const int SEED = 12345;

    // 60x40m 맵(가운데가 원점)
    private static readonly Bounds AREA = new(Vector3.zero, new Vector3(60f, 1f, 40f));

    private static bool IsSecondary(float _x, float _z, float _ratio, int _seed = SEED)
    {
        return StageTreePicker.IsSecondary(new Vector3(_x, 0f, _z), AREA, _ratio, BORDER_WOBBLE, _seed);
    }

    // 1m 간격 격자에서 두 번째 나무 비율
    private static float SecondaryFraction(float _ratio, int _seed)
    {
        int _secondary = 0;
        int _total = 0;
        for (int _x = -30; _x <= 30; _x++)
        {
            for (int _z = -20; _z <= 20; _z++)
            {
                _total++;
                if (IsSecondary(_x, _z, _ratio, _seed))
                {
                    _secondary++;
                }
            }
        }

        return (float)_secondary / _total;
    }

    [Test]
    public void RatioZero_AllPrimary()
    {
        Assert.AreEqual(0f, SecondaryFraction(0f, SEED));
    }

    [Test]
    public void RatioOne_AllSecondary()
    {
        Assert.AreEqual(1f, SecondaryFraction(1f, SEED));
    }

    [Test]
    public void Ratio30_RoughlyThirtyPercent()
    {
        foreach (int _seed in new[] { 1, 7, 12345, 99999 })
        {
            Assert.AreEqual(0.3f, SecondaryFraction(0.3f, _seed), 0.05f, $"seed {_seed}");
        }
    }

    [Test]
    public void Center_IsPrimary()
    {
        // 플레이어 시작 자리 주변은 비율이 높아도 쉬운 나무다.
        Assert.IsFalse(IsSecondary(0f, 0f, 0.3f));
        Assert.IsFalse(IsSecondary(3f, -2f, 0.3f));
        Assert.IsFalse(IsSecondary(0f, 0f, 0.8f));
    }

    [Test]
    public void Corners_AreSecondary()
    {
        Assert.IsTrue(IsSecondary(30f, 20f, 0.3f));
        Assert.IsTrue(IsSecondary(-30f, 20f, 0.3f));
        Assert.IsTrue(IsSecondary(30f, -20f, 0.3f));
        Assert.IsTrue(IsSecondary(-30f, -20f, 0.3f));
    }

    [Test]
    public void EveryEdge_HasSecondary()
    {
        // 위·아래·왼쪽·오른쪽 어느 방향으로 가도 끝에는 단단한 나무가 있다.
        Assert.IsTrue(IsSecondary(0f, 20f, 0.3f));
        Assert.IsTrue(IsSecondary(0f, -20f, 0.3f));
        Assert.IsTrue(IsSecondary(30f, 0f, 0.3f));
        Assert.IsTrue(IsSecondary(-30f, 0f, 0.3f));
    }

    [Test]
    public void SameSeed_SameResult()
    {
        bool _first = IsSecondary(20.3f, -14.5f, 0.3f);
        for (int _i = 0; _i < 5; _i++)
        {
            Assert.AreEqual(_first, IsSecondary(20.3f, -14.5f, 0.3f));
        }
    }
}
