using System.Collections.Generic;

// 가방이 가득 찼을 때 휘두르기가 칠 수 있는 나무(순수).
public static class FullBagTargets
{
    /// <summary>유물 나무(씨앗)만 남기고 나머지 번호는 목록에서 뺀다. 남은 나무가 있으면 true.</summary>
    public static bool KeepRelics(IForest _forest, List<int> _trees)
    {
        _trees.RemoveAll(_index => !_forest.IsRelic(_index));
        return _trees.Count > 0;
    }
}
