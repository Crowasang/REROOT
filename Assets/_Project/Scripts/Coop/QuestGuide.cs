using System.Collections.Generic;

// 퀘스트 칸에 지금 무엇을 보일지 고른다(순수).
// 움직이기·베기 키는 각자 화면에서 처음 한 번만 알려 주고(나중에 들어온 사람도 조작키를 본다), 나머지는 팀 튜토리얼 단계를 따른다.
// 유물 나무를 베어 씨앗을 얻었는데 씨앗 강화를 아직 하나도 안 샀으면 그 안내를 띄우고, 맨 마지막에 숲 지도 키를 처음 한 번만(그 판에서 열어 볼 때까지) 알려 준다.
public static class QuestGuide
{
    public const string MOVE_TEXT = "Try moving around";
    public const string SEED_TEXT = "Buy an upgrade in the Seeds tab";
    public const string MAP_TEXT = "Open the forest map";
    public const string CHOP_TEXT = "Chop down trees";

    /// <summary>보일 것이 없으면 null.</summary>
    public static Quest? Pick(bool _hasMoved, bool _hasSwung, IReadOnlyList<TutorialStep> _steps, int _stepIndex, int _progress, bool _needsSeedUpgrade = false, bool _needsMap = false)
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

        if (_step != null)
        {
            return new Quest(KeyOf(_step.Goal), _step.Text, _progress, _step.Target);
        }

        if (_needsSeedUpgrade)
        {
            return new Quest(QuestKey.Upgrades, SEED_TEXT);
        }

        return _needsMap ? new Quest(QuestKey.Map, MAP_TEXT) : null;
    }

    /// <summary>씨앗은 있는데 씨앗 강화를 아직 하나도 안 샀는지. 하나라도 사면 다시 뜨지 않는다(저장할 것이 없다).</summary>
    public static bool NeedsSeedUpgrade(int _seeds, IReadOnlyList<UpgradeData> _upgrades, IUpgradeService _levels)
    {
        if (_seeds <= 0)
        {
            return false;
        }

        foreach (UpgradeData _upgrade in _upgrades)
        {
            if (_upgrade != null && _upgrade.Currency == UpgradeCurrency.Seed && _levels.GetLevel(_upgrade) > 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>숲 지도 안내를 띄울지. 이번 판을 시작하기 전에 이미 본 안내면 열어 보지 않았어도 다시 띄우지 않는다.</summary>
    public static bool NeedsMap(bool _hasOpenedMap, bool _hasSeenBefore) => !_hasOpenedMap && !_hasSeenBefore;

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
