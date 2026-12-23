using NUnit.Framework;

// 작업 스레드: 많은 PC에서는 줄이고, 적은 PC에서는 그대로 둔다.
public class WorkerThreadPolicyTests
{
    [TestCase(11, 4)]
    [TestCase(23, 4)]
    [TestCase(4, 4)]
    [TestCase(3, 3)]
    [TestCase(1, 1)]
    public void Count_IsCapped(int _available, int _expected)
    {
        Assert.AreEqual(_expected, WorkerThreadPolicy.Count(_available));
    }
}
