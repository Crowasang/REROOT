using System.Collections.Generic;

// 퀘스트 칸에 지금 무엇을 보일지 고른다(순수).
// 움직이기·베기 키는 각자 화면에서 처음 한 번만 알려 주고(나중에 들어온 사람도 조작키를 본다), 나머지는 팀 튜토리얼 단계를 따른다.
public static class QuestGuide
{
    public const string MOVE_TEXT = "Try moving around";
    public const string CHOP_TEXT = "Chop down trees";

    /// <summary>보일 것이 없으면 null.</summary>
    public static Quest? Pick(bool _hasMoved, bool _hasSwung, IReadOnlyList<TutorialStep> _steps, int _stepIndex, int _progress)
    {
        if (!_hasMoved)
        {
            return new Quest(QuestKey.Move, MOVE_TEXT);
        }

        TutorialStep _step = _stepIndex >= 0 && _stepIndex < _steps.Count ? _steps[_stepIndex] : null;
        // 팀이 베기 단계면 그 단계가 이미 베기 키를 알려 준다.
        if (!_hasSwung && (_step == null || _step.Goal != TutorialGoal.FellTrees))
        {
            return new Quest(QuestKey.MouseLeft, CHOP_TEXT);
        }

        return _step != null ? new Quest(KeyOf(_step.Goal), _step.Text, _progress, _step.Target) : null;
    }

    private static QuestKey KeyOf(TutorialGoal _goal)
    {
        return _goal switch
        {
            TutorialGoal.FeedWood => QuestKey.Interact,
            TutorialGoal.BuyUpgrade => QuestKey.Upgrades,
            _ => QuestKey.MouseLeft,
        };
    }
}
