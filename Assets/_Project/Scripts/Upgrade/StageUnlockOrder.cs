using System.Collections.Generic;

// 스테이지 해금 순서 규칙. 해금 노드가 트리의 여러 갈래에 흩어져 있어도 스테이지는 순서대로 연다.
// 바로 앞 스테이지가 열려 있어야 다음 스테이지 해금을 살 수 있다(트리 연결선과는 따로).
public static class StageUnlockOrder
{
    /// <summary>이 강화가 어떤 스테이지의 해금이면 그 바로 앞 스테이지. 스테이지 해금이 아니거나 첫 스테이지면 null.</summary>
    public static StageData PreviousStage(IReadOnlyList<StageData> _stages, UpgradeData _upgrade)
    {
        if (_stages == null || _upgrade == null)
        {
            return null;
        }

        StageData _previous = null;
        foreach (StageData _stage in _stages)
        {
            if (_stage == null)
            {
                continue;
            }

            if (_stage.UnlockUpgrade == _upgrade)
            {
                return _previous;
            }

            _previous = _stage;
        }

        return null;
    }

    /// <summary>바로 앞 스테이지가 열려 있는지. 스테이지 해금이 아니면 항상 true.</summary>
    public static bool IsPreviousStageOpen(IUpgradeService _upgrades, IReadOnlyList<StageData> _stages, UpgradeData _upgrade)
    {
        StageData _previous = PreviousStage(_stages, _upgrade);
        return _previous == null || _previous.UnlockUpgrade == null || _upgrades.GetLevel(_previous.UnlockUpgrade) > 0;
    }
}
