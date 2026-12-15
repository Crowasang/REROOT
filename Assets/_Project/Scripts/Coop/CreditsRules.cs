// 엔딩 크레딧 진행 규칙(순수). 크레딧은 연출 시간표의 Credits 단계에서만 올라가고, 그 단계에서 모두 표를 내면 일찍 끝난다.
public static class CreditsRules
{
    public static bool IsRolling(EndingPhase _phase)
    {
        return _phase == EndingPhase.Credits;
    }

    /// <summary>크레딧 단계 진행(0~1) → 줄 묶음 위치(0~1). 마지막 _holdSeconds초는 마지막 줄이 가운데 머물도록 그 전에 1이 된다.</summary>
    public static float ScrollProgress(float _phaseProgress, float _creditsSeconds, float _holdSeconds)
    {
        float _scrollSeconds = _creditsSeconds - _holdSeconds;
        if (_scrollSeconds <= 0f)
        {
            return UnityEngine.Mathf.Clamp01(_phaseProgress);
        }

        return UnityEngine.Mathf.Clamp01(_phaseProgress * _creditsSeconds / _scrollSeconds);
    }

    public static bool ShouldEndEarly(EndingPhase _phase, bool _allVoted)
    {
        return _phase == EndingPhase.Credits && _allVoted;
    }
}
