// 일꾼 판단(CrewBrain)에 넘기는 지금 상황.
public readonly struct CrewSnapshot
{
    public CrewSnapshot(bool _canWork, bool _hasTarget, bool _targetStanding, bool _atTarget,
        bool _backpackFull, bool _backpackEmpty, bool _atGrinder, bool _feedDone)
    {
        CanWork = _canWork;
        HasTarget = _hasTarget;
        TargetStanding = _targetStanding;
        AtTarget = _atTarget;
        BackpackFull = _backpackFull;
        BackpackEmpty = _backpackEmpty;
        AtGrinder = _atGrinder;
        FeedDone = _feedDone;
    }

    // 나무를 벨 수 있는 판 상태인지(Playing).
    public bool CanWork { get; }
    // 맡은(예약한) 나무가 있는지.
    public bool HasTarget { get; }
    // 맡은 나무가 아직 서 있는지(다른 사람이 먼저 쓰러뜨리면 false).
    public bool TargetStanding { get; }
    // 맡은 나무 앞에 도착했는지.
    public bool AtTarget { get; }
    public bool BackpackFull { get; }
    public bool BackpackEmpty { get; }
    // 분쇄기 옆 자기 자리에 도착했는지.
    public bool AtGrinder { get; }
    // 넣기가 끝났는지(가방을 다 넣음).
    public bool FeedDone { get; }
}
