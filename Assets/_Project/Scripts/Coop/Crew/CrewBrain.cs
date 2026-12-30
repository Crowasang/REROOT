// 일꾼 판단 상태 기계(순수). 지금 일과 상황을 받아 다음 일을 정한다. 나무 고르기·이동은 부르는 쪽(CrewWorker)이 한다.
public static class CrewBrain
{
    /// <summary>벨 나무를 못 찾았을 때 할 일. 가방에 목재가 있으면 넣고 나서 쉰다(들고 서 있으면 그 골드가 묶인다).</summary>
    public static CrewState WhenNoTree(bool _isBackpackEmpty) => _isBackpackEmpty ? CrewState.Idle : CrewState.GoToGrinder;

    public static CrewState Next(CrewState _current, in CrewSnapshot _s)
    {
        // 벨 수 없을 때(숲을 다 벰 등): 가방이 남았으면 넣고 쉰다.
        if (!_s.CanWork)
        {
            if (_current == CrewState.Unload)
            {
                return _s.FeedDone || _s.BackpackEmpty ? CrewState.Idle : CrewState.Unload;
            }

            if (_s.BackpackEmpty)
            {
                return CrewState.Idle;
            }

            return _s.AtGrinder ? CrewState.Unload : CrewState.GoToGrinder;
        }

        if (_current == CrewState.Unload)
        {
            return _s.FeedDone || _s.BackpackEmpty ? CrewState.GoToTree : CrewState.Unload;
        }

        // 한 번 돌아가기 시작하면 분쇄기까지 간다. 회수로 가방이 비면 다시 나무로.
        if (_current == CrewState.GoToGrinder)
        {
            if (_s.BackpackEmpty)
            {
                return CrewState.GoToTree;
            }

            return _s.AtGrinder ? CrewState.Unload : CrewState.GoToGrinder;
        }

        if (_s.BackpackFull)
        {
            return CrewState.GoToGrinder;
        }

        // 맡은 나무가 없거나 쓰러졌으면 다시 고르러 간다(고를 나무가 없으면 부르는 쪽이 Idle로 둔다).
        if (!_s.HasTarget || !_s.TargetStanding)
        {
            return CrewState.GoToTree;
        }

        return _s.AtTarget ? CrewState.Chop : CrewState.GoToTree;
    }
}
