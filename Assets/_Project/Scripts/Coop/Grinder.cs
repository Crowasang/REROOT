using UnityEngine;

// 한 사람이 분쇄기에 목재를 갈아 넣는 속도 계산(순수 계산). 소수 부분은 다음 틱으로 넘긴다.
public sealed class Grinder
{
    // 부동소수 오차(0.1 * 10 = 0.99999)로 한 틱 늦게 갈리지 않게 하는 여유.
    private const float EPSILON = 1e-4f;

    private float _woodPerSecond;
    private float _carry;

    public Grinder(float _woodPerSecond)
    {
        SetWoodPerSecond(_woodPerSecond);
    }

    /// <summary>갈기 속도를 바꾼다(분쇄 속도 강화). 다음 Tick부터 적용되고, 쌓아 둔 소수 부분은 그대로 둔다.</summary>
    public void SetWoodPerSecond(float _woodPerSecond)
    {
        this._woodPerSecond = Mathf.Max(0f, _woodPerSecond);
    }

    /// <summary>_deltaSeconds 동안 갈 양을 돌려준다. _available(가방에 든 양)을 넘지 않고, 가방이 비면 누적도 쌓지 않는다.</summary>
    public int Tick(float _deltaSeconds, int _available)
    {
        if (_available <= 0)
        {
            _carry = 0f;
            return 0;
        }

        _carry += _woodPerSecond * Mathf.Max(0f, _deltaSeconds);
        int _amount = Mathf.Min(Mathf.FloorToInt(_carry + EPSILON), _available);
        // 가방 양에 막혀 못 간 정수 몫은 버린다(나중에 한꺼번에 갈리지 않게). 1 미만의 소수 부분만 다음 틱으로 넘긴다.
        _carry = Mathf.Max(0f, _carry - _amount);
        _carry -= Mathf.Floor(_carry);
        return _amount;
    }

    /// <summary>쌓아 둔 소수 부분을 버린다(E를 뗐거나 범위를 벗어났을 때).</summary>
    public void Stop()
    {
        _carry = 0f;
    }
}
