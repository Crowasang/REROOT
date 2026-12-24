/// <summary>목재 하나를 갈아 받는 골드(순수). 분쇄기와 황금 통나무가 같이 쓴다.</summary>
public static class GoldPerWood
{
    /// <summary>강화까지 더한 목재당 골드에 접속 인원 배율(CoopSettings.GoldByPlayers)을 곱한다.</summary>
    public static float Evaluate(IStatService _stats, CoopSettings _settings, int _players)
        => _stats.Evaluate(StatType.MoneyPerWood, _settings.MoneyPerWood) * PlayerCountScaling.Pick(_settings.GoldByPlayers, _players);
}
