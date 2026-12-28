using System.Threading;
using NUnit.Framework;

// 접속 시도: 준비 중 Back(취소)이면 그 시도는 이어지지 않고, 늦게 끝난 옛 시도가 새 시도를 끝내지 않는다.
public class ConnectAttemptTests
{
    private ConnectAttempt _attempt;

    [SetUp]
    public void SetUp()
    {
        _attempt = new ConnectAttempt();
    }

    [TearDown]
    public void TearDown()
    {
        _attempt.Dispose();
    }

    [Test]
    public void Begin_ThenEnd_Completes()
    {
        CancellationToken _token = _attempt.Begin();

        Assert.IsTrue(_attempt.IsRunning);
        Assert.IsFalse(_token.IsCancellationRequested);
        Assert.IsTrue(_attempt.End(_token));
        Assert.IsFalse(_attempt.IsRunning);
    }

    [Test]
    public void Cancel_StopsAttempt()
    {
        CancellationToken _token = _attempt.Begin();

        Assert.IsTrue(_attempt.Cancel());

        Assert.IsTrue(_token.IsCancellationRequested);
        Assert.IsFalse(_attempt.IsRunning);
        Assert.IsFalse(_attempt.End(_token));
    }

    [Test]
    public void Cancel_WithoutAttempt_ReturnsFalse()
    {
        Assert.IsFalse(_attempt.Cancel());

        _attempt.End(_attempt.Begin());

        Assert.IsFalse(_attempt.Cancel());
    }

    [Test]
    public void OldAttemptEndingLate_DoesNotEndNewOne()
    {
        CancellationToken _old = _attempt.Begin();
        _attempt.Cancel();
        CancellationToken _new = _attempt.Begin();

        Assert.IsFalse(_attempt.End(_old));

        Assert.IsTrue(_attempt.IsRunning);
        Assert.IsFalse(_new.IsCancellationRequested);
        Assert.IsTrue(_attempt.End(_new));
    }

    [Test]
    public void Dispose_CancelsRunningAttempt()
    {
        CancellationToken _token = _attempt.Begin();

        _attempt.Dispose();

        Assert.IsTrue(_token.IsCancellationRequested);
    }
}
