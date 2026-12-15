// 강화 레벨·열림·환생 횟수·보유 재화로 노드를 어떤 모습으로 보여줄지 정한다.
public static class UpgradeNodeStateResolver
{
    /// <summary>previousStageOpen: 스테이지 해금 노드면 바로 앞 스테이지가 열렸는지(아니면 true).</summary>
    public static UpgradeNodeState Resolve(IUpgradeService _upgrades, UpgradeData _upgrade, long _balance, int _prestigeCount, bool _previousStageOpen = true)
    {
        if (_upgrades.IsMaxLevel(_upgrade))
        {
            return UpgradeNodeState.Maxed;
        }

        // 이미 산 강화는 선행 조건과 상관없이 보인다(선행 조건이 나중에 생긴 세이브 대비).
        if (_upgrades.GetLevel(_upgrade) >= 1)
        {
            return UpgradeNodeState.Owned;
        }

        if (!_upgrades.IsUnlocked(_upgrade))
        {
            return UpgradeNodeState.Hidden;
        }

        if (!_previousStageOpen)
        {
            return UpgradeNodeState.NeedsPreviousStage;
        }

        if (!IsPrestigeEnough(_upgrade, _prestigeCount))
        {
            return UpgradeNodeState.NeedsPrestige;
        }

        return _upgrades.GetNextCost(_upgrade) <= _balance ? UpgradeNodeState.Affordable : UpgradeNodeState.TooExpensive;
    }

    /// <summary>
    /// Tab 강화창 카드 모습. 한 번 산 카드(Owned)도 다 사기 전까지는 다시 살 수 있으니 돈이 되면 Affordable(초록, 구매 버튼 켜짐),
    /// 모자라면 TooExpensive로 보인다. 나머지 상태는 그대로. (씨앗 트리는 Owned로 길을 여니 Resolve 결과를 그대로 쓴다.)
    /// </summary>
    public static UpgradeNodeState ForCard(UpgradeNodeState _state, bool _canAfford)
    {
        if (_state != UpgradeNodeState.Owned)
        {
            return _state;
        }

        return _canAfford ? UpgradeNodeState.Affordable : UpgradeNodeState.TooExpensive;
    }

    /// <summary>환생 횟수 조건(4·6·8스테이지 해금 등)을 채웠는지.</summary>
    public static bool IsPrestigeEnough(UpgradeData _upgrade, int _prestigeCount)
    {
        return _prestigeCount >= _upgrade.RequiredPrestiges;
    }
}
