using NUnit.Framework;

// 일꾼 판단 상태 기계. 스냅샷 순서: 일할 수 있음, 맡은 나무 있음, 그 나무가 서 있음, 나무 앞에 도착,
// 가방 참, 가방 빔, 분쇄기 자리 도착, 넣기 끝.
public class CrewBrainTests
{
    private static CrewSnapshot Snap(bool _canWork = true, bool _hasTarget = true, bool _targetStanding = true, bool _atTarget = false,
        bool _full = false, bool _empty = false, bool _atGrinder = false, bool _feedDone = false)
    {
        return new CrewSnapshot(_canWork, _hasTarget, _targetStanding, _atTarget, _full, _empty, _atGrinder, _feedDone);
    }

    [Test]
    public void Idle_WhenCannotWork_AndEmpty()
    {
        Assert.AreEqual(CrewState.Idle, CrewBrain.Next(CrewState.Chop, Snap(_canWork: false, _empty: true)));
    }

    [Test]
    public void CannotWork_WithWood_GoesToGrinder()
    {
        // 숲을 다 벤 뒤(Cleared)에도 가방에 남은 목재는 넣고 쉰다.
        Assert.AreEqual(CrewState.GoToGrinder, CrewBrain.Next(CrewState.Chop, Snap(_canWork: false)));
    }

    [Test]
    public void CannotWork_UnloadFinished_GoesIdle()
    {
        Assert.AreEqual(CrewState.Idle, CrewBrain.Next(CrewState.Unload, Snap(_canWork: false, _feedDone: true)));
    }

    // 벨 나무를 못 찾으면(남은 게 유물뿐이거나 다른 일꾼이 다 맡음) 가방에 든 것은 넣고 쉰다.
    [TestCase(false, CrewState.GoToGrinder)]
    [TestCase(true, CrewState.Idle)]
    public void NoTreeFound_UnloadsBeforeResting(bool _isBackpackEmpty, CrewState _expected)
        => Assert.AreEqual(_expected, CrewBrain.WhenNoTree(_isBackpackEmpty));

    [Test]
    public void Arrived_StartsChop()
    {
        Assert.AreEqual(CrewState.Chop, CrewBrain.Next(CrewState.GoToTree, Snap(_atTarget: true)));
    }

    [Test]
    public void Walking_NotArrived_KeepsWalking()
    {
        Assert.AreEqual(CrewState.GoToTree, CrewBrain.Next(CrewState.GoToTree, Snap()));
    }

    [Test]
    public void FullBackpack_GoesToGrinder()
    {
        Assert.AreEqual(CrewState.GoToGrinder, CrewBrain.Next(CrewState.Chop, Snap(_atTarget: true, _full: true)));
    }

    [Test]
    public void TargetFelledByOther_RepicksTree()
    {
        Assert.AreEqual(CrewState.GoToTree, CrewBrain.Next(CrewState.Chop, Snap(_atTarget: true, _targetStanding: false)));
    }

    [Test]
    public void RecallEmptiedBackpack_OnWayToGrinder_ReturnsToTree()
    {
        Assert.AreEqual(CrewState.GoToTree, CrewBrain.Next(CrewState.GoToGrinder, Snap(_empty: true)));
    }

    [Test]
    public void OnWayToGrinder_NotFullAnymore_KeepsGoing()
    {
        // 회수로 조금 줄어 가득 차지 않아도 한 번 돌아가기 시작했으면 분쇄기까지 간다.
        Assert.AreEqual(CrewState.GoToGrinder, CrewBrain.Next(CrewState.GoToGrinder, Snap()));
    }

    [Test]
    public void AtGrinder_Unloads()
    {
        Assert.AreEqual(CrewState.Unload, CrewBrain.Next(CrewState.GoToGrinder, Snap(_full: true, _atGrinder: true)));
    }

    [Test]
    public void UnloadDone_GoesBackToTree()
    {
        Assert.AreEqual(CrewState.GoToTree, CrewBrain.Next(CrewState.Unload, Snap(_atGrinder: true, _feedDone: true)));
    }

    [Test]
    public void Unload_KeepsGoingUntilDone()
    {
        Assert.AreEqual(CrewState.Unload, CrewBrain.Next(CrewState.Unload, Snap(_full: true, _atGrinder: true)));
    }

    [Test]
    public void Idle_CanWork_NoTarget_GoesToTree()
    {
        // 고를 나무가 없으면 호출 쪽이 다시 Idle로 둔다.
        Assert.AreEqual(CrewState.GoToTree, CrewBrain.Next(CrewState.Idle, Snap(_hasTarget: false, _empty: true)));
    }
}
