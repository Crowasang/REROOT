// Lucky Harvest: 확률로 목재를 두 배로 받는다. 주사위 값(roll)을 밖에서 넣는 순수 계산.
public static class LuckyDrop
{
    /// <summary>roll(0~1)이 chance보다 작으면 두 배, 아니면 그대로.</summary>
    public static int Apply(int _amount, float _chance, float _roll)
    {
        return _roll < _chance ? _amount * 2 : _amount;
    }
}
