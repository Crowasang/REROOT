using NUnit.Framework;

// 분쇄기 안(투입구): 넣은 목재는 제한 없이 다 받고, 분쇄기가 조금씩 꺼내 간다.
public class GrinderHopperTests
{
    [Test]
    public void Add_LargeAmount_StoresAll()
    {
        GrinderHopper _hopper = new();

        Assert.AreEqual(1_000_000, _hopper.Add(1_000_000));
        Assert.AreEqual(500, _hopper.Add(500));
        Assert.AreEqual(1_000_500, _hopper.Stored);
    }

    [Test]
    public void Add_NonPositive_ReturnsZero()
    {
        GrinderHopper _hopper = new();

        Assert.AreEqual(0, _hopper.Add(0));
        Assert.AreEqual(0, _hopper.Add(-3));
        Assert.AreEqual(0, _hopper.Stored);
    }

    [Test]
    public void Take_MoreThanStored_ReturnsStored()
    {
        GrinderHopper _hopper = new();
        _hopper.Add(5);

        Assert.AreEqual(5, _hopper.Take(8));
        Assert.AreEqual(0, _hopper.Stored);
    }

    [Test]
    public void Take_NonPositive_ReturnsZero()
    {
        GrinderHopper _hopper = new();
        _hopper.Add(5);

        Assert.AreEqual(0, _hopper.Take(-1));
        Assert.AreEqual(5, _hopper.Stored);
    }

    [Test]
    public void Clear_EmptiesHopper()
    {
        GrinderHopper _hopper = new();
        _hopper.Add(5);
        _hopper.Clear();

        Assert.AreEqual(0, _hopper.Stored);
    }

    // 갈기가 넣기보다 빨라 안에 든 양이 늘지 않아도 넣은 걸 알 수 있게 총량을 센다(넣기 소리·튜토리얼).
    [Test]
    public void TotalAdded_CountsEveryAdd_AndIgnoresTakeAndClear()
    {
        GrinderHopper _hopper = new();
        _hopper.Add(5);
        _hopper.Take(5);
        _hopper.Add(3);
        _hopper.Add(-2);
        _hopper.Clear();

        Assert.AreEqual(8L, _hopper.TotalAdded);
    }

    [Test]
    public void TotalAdded_BeyondIntRange_DoesNotOverflow()
    {
        GrinderHopper _hopper = new();
        _hopper.Add(int.MaxValue);
        _hopper.Take(int.MaxValue);
        _hopper.Add(10);

        Assert.AreEqual((long)int.MaxValue + 10L, _hopper.TotalAdded);
    }

    [Test]
    public void Restore_SetsStoredWithoutCountingAsAdded()
    {
        GrinderHopper _hopper = new();

        _hopper.Restore(50);

        Assert.AreEqual(50, _hopper.Stored);
        Assert.AreEqual(0, _hopper.TotalAdded);
    }

    [Test]
    public void Restore_Negative_StoresZero()
    {
        GrinderHopper _hopper = new();
        _hopper.Add(5);

        _hopper.Restore(-3);

        Assert.AreEqual(0, _hopper.Stored);
    }
}
