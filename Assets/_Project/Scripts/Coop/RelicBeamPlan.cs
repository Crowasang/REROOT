using System.Collections.Generic;

// 빛기둥을 세울 유물(순수 계산): 이번 숲의 유물 자리 중 아직 서 있는 것만, 유물 순서대로.
public static class RelicBeamPlan
{
    public static List<int> StandingRelics(IForest _forest)
    {
        List<int> _standing = new();
        foreach (int _slot in _forest.RelicSlots)
        {
            if (_forest.IsStanding(_slot))
            {
                _standing.Add(_slot);
            }
        }

        return _standing;
    }
}
