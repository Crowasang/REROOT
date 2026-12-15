// 엔딩 크레딧 진행 규칙(순수). 크레딧은 연출 시간표의 Credits 단계에서만 올라가고, 그 단계에서 모두 표를 내면 일찍 끝난다.
public static class CreditsRules
{
    public static bool IsRolling(EndingPhase _phase)
    {
        return _phase == EndingPhase.Credits;
    }

    public static bool ShouldEndEarly(EndingPhase _phase, bool _allVoted)
    {
        return _phase == EndingPhase.Credits && _allVoted;
    }
}
