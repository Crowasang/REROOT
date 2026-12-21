using NUnit.Framework;

// 간 목재 → 골드: 소수 배율(+25%)도 남은 몫을 넘겨 잃지 않고, 행운이면 이번 몫이 두 배.
public class GoldPayoutTests
{
    [Test]
    public void Take_WholeRate_Multiplies()
    {
        Assert.AreEqual(30, new GoldPayout().Take(10, 3f, false));
    }

    [Test]
    public void Take_FractionalRate_CarriesRemainder()
    {
        GoldPayout _payout = new();
        long _total = 0;
        for (int i = 0; i < 100; i++)
        {
            _total += _payout.Take(1, 1.25f, false);
        }

        Assert.AreEqual(125, _total);
    }

    [Test]
    public void Take_TenthRate_NoFloatLoss()
    {
        GoldPayout _payout = new();
        long _total = 0;
        for (int i = 0; i < 10; i++)
        {
            _total += _payout.Take(1, 0.1f, false);
        }

        Assert.AreEqual(1, _total);
    }

    [Test]
    public void Take_Doubled_OnlyThisShare()
    {
        GoldPayout _payout = new();
        Assert.AreEqual(20, _payout.Take(5, 2f, true));
        Assert.AreEqual(10, _payout.Take(5, 2f, false));
    }

    [Test]
    public void Take_NegativeInput_PaysNothing()
    {
        Assert.AreEqual(0, new GoldPayout().Take(-5, 2f, false));
        Assert.AreEqual(0, new GoldPayout().Take(5, -2f, false));
    }
}
