using UnityEngine;

// 간 목재를 골드로 바꾸는 계산(순수). 목재당 골드가 1.25처럼 소수여도 남은 몫을 다음으로 넘겨 잃지 않는다.
public sealed class GoldPayout
{
    // 부동소수 오차(0.1을 열 번 더해 0.99999)로 1골드 늦게 나오지 않게 하는 여유.
    private const double EPSILON = 1e-4;

    private double _carry;

    /// <summary>목재 _wood개를 갈아 받는 골드. _isDoubled(행운)면 이번 몫이 두 배다.</summary>
    public long Take(int _wood, float _goldPerWood, bool _isDoubled)
    {
        double _gold = (double)Mathf.Max(0, _wood) * Mathf.Max(0f, _goldPerWood);
        _carry += _isDoubled ? _gold * 2.0 : _gold;
        long _whole = (long)System.Math.Floor(_carry + EPSILON);
        _carry -= _whole;
        return _whole;
    }
}
