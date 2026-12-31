using UnityEngine;

// 목재 회수 한 번에 보낼 양(순수).
public static class WarpAmount
{
    /// <summary>가방 최대치 × 비율(올림, 가방에 든 양을 넘지 않음). 비율이 0 이하면 0.</summary>
    public static int Of(int _wood, int _capacity, float _share)
    {
        // 0.0001은 0.3 × 1000이 300.00001이 되어 하나 더 올림되는 것을 막는다.
        return _wood <= 0 || _share <= 0f ? 0 : Mathf.Min(_wood, Mathf.CeilToInt(_capacity * _share - 0.0001f));
    }
}
