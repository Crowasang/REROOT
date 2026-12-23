using NUnit.Framework;

// 수직 동기화 감시: 제한보다 뚜렷이 빠르게 두 번 이어지면 고장으로 본다. 잠깐 튄 것은 넘긴다.
public class VSyncWatchTests
{
    [Test]
    public void FarOverLimitTwice_IsBroken()
    {
        VSyncWatch _watch = new();

        Assert.IsFalse(_watch.Report(400, 1.0, 60));
        Assert.IsTrue(_watch.Report(400, 1.0, 60));
        Assert.IsTrue(_watch.IsBroken);
        // 한 번만 알린다.
        Assert.IsFalse(_watch.Report(400, 1.0, 60));
    }

    [Test]
    public void NearLimit_IsWorking()
    {
        VSyncWatch _watch = new();
        for (int i = 0; i < 10; i++)
        {
            Assert.IsFalse(_watch.Report(62, 1.0, 60));
        }

        Assert.IsFalse(_watch.IsBroken);
    }

    [Test]
    public void SingleBurst_IsIgnored()
    {
        VSyncWatch _watch = new();
        _watch.Report(400, 1.0, 60);
        _watch.Report(60, 1.0, 60);
        _watch.Report(400, 1.0, 60);

        Assert.IsFalse(_watch.IsBroken);
    }

    [Test]
    public void Restart_ForgetsEarlierSample()
    {
        VSyncWatch _watch = new();
        _watch.Report(400, 1.0, 60);
        _watch.Restart();
        _watch.Report(400, 1.0, 60);

        Assert.IsFalse(_watch.IsBroken);
    }

    [Test]
    public void NoTimePassed_IsIgnored()
    {
        VSyncWatch _watch = new();
        _watch.Report(5, 0.0, 60);
        _watch.Report(5, 0.0, 60);

        Assert.IsFalse(_watch.IsBroken);
    }
}
