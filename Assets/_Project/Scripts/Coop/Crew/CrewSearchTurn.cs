// 서버 전용(순수). 나무 찾기 차례표: 한 프레임에 일꾼 한 명만 찾는다.
// 정화의 물결이 나무를 한꺼번에 쓰러뜨리면 일꾼 모두가 같은 프레임에 새 나무를 찾아 그 프레임이 튄다.
public sealed class CrewSearchTurn
{
    private int _lastFrame = -1;

    /// <summary>이번 프레임에 아직 아무도 찾지 않았으면 차례를 받는다. false면 다음 프레임에 다시 묻는다.</summary>
    public bool TryTake(int _frame)
    {
        if (_frame == _lastFrame)
        {
            return false;
        }

        _lastFrame = _frame;
        return true;
    }
}
