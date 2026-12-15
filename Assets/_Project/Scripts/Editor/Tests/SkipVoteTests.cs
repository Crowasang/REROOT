using NUnit.Framework;

// 크레딧 건너뛰기 표: 지금 접속한 사람 중 낸 사람만 세고, 접속자가 모두 내면 끝난다.
public class SkipVoteTests
{
    private SkipVote _vote;

    [SetUp]
    public void SetUp()
    {
        _vote = new SkipVote();
    }

    [Test]
    public void Count_OnlyConnectedVoters()
    {
        _vote.Add(1);
        _vote.Add(5);

        Assert.AreEqual(1, _vote.Count(new ulong[] { 1, 2 }));
    }

    [Test]
    public void AllVoted_FalseWithNoVotes()
    {
        Assert.IsFalse(_vote.AllVoted(new ulong[] { 1, 2 }));
    }

    [Test]
    public void AllVoted_FalseWhenNobodyConnected()
    {
        _vote.Add(1);

        Assert.IsFalse(_vote.AllVoted(new ulong[0]));
    }

    [Test]
    public void AllVoted_AfterNonVoterLeaves()
    {
        _vote.Add(1);

        Assert.IsFalse(_vote.AllVoted(new ulong[] { 1, 2 }));
        Assert.IsTrue(_vote.AllVoted(new ulong[] { 1 }));
    }

    [Test]
    public void Add_SameClientTwice_CountsOnce()
    {
        _vote.Add(1);
        _vote.Add(1);

        Assert.AreEqual(1, _vote.Count(new ulong[] { 1, 2 }));
    }

    [Test]
    public void Clear_RemovesVotes()
    {
        _vote.Add(1);
        _vote.Clear();

        Assert.AreEqual(0, _vote.Count(new ulong[] { 1 }));
    }
}
