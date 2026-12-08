using UnityEngine;

// 분쇄기 투입구(순수 계산): 넣은 목재를 제한 없이 받고, 분쇄기가 조금씩 꺼내 간다.
public sealed class GrinderHopper
{
    private int _stored;

    public int Stored => _stored;

    /// <summary>_amount만큼 넣고, 실제로 받은 양을 돌려준다(음수·0은 무시).</summary>
    public int Add(int _amount)
    {
        if (_amount <= 0)
        {
            return 0;
        }

        _stored += _amount;
        return _amount;
    }

    /// <summary>_amount만큼 꺼내고, 실제로 꺼낸 양을 돌려준다.</summary>
    public int Take(int _amount)
    {
        if (_amount <= 0)
        {
            return 0;
        }

        int _taken = Mathf.Min(_amount, _stored);
        _stored -= _taken;
        return _taken;
    }

    /// <summary>투입구를 비운다(REROOT).</summary>
    public void Clear()
    {
        _stored = 0;
    }
}
