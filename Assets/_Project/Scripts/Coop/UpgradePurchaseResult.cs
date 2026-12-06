// 팀 강화 구매 요청에 대한 호스트의 답. 요청한 사람에게만 온다(산 연출·거절 흔들기용).
public readonly struct UpgradePurchaseResult
{
    public UpgradePurchaseResult(UpgradeData _upgrade, bool _isSuccess)
    {
        Upgrade = _upgrade;
        IsSuccess = _isSuccess;
    }

    public UpgradeData Upgrade { get; }

    public bool IsSuccess { get; }
}
