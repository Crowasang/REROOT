using UnityEngine;

// 분쇄기 투입구(순수 계산): 넣은 목재를 제한 없이 받고, 분쇄기가 조금씩 꺼내 간다.
public sealed class GrinderHopper
{
    private int _stored;
    private long _totalAdded;

    public int Stored => _stored;

    /// <summary>지금까지 넣은 총량. 갈거나 비워도 줄지 않는다(갈기가 빨라 안에 든 양이 안 늘어도 넣은 걸 알 수 있게).</summary>
    public long TotalAdded => _totalAdded;

    /// <summary>_amount만큼 넣고, 실제로 받은 양을 돌려준다(음수·0은 무시).</summary>
    public int Add(int _amount)
    {
        if (_amount <= 0)
        {
            return 0;
        }

        _stored += _amount;
        _totalAdded += _amount;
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

    /// <summary>세이브에서 되살린다: 안에 든 양만 _amount로 맞추고 넣은 총량은 늘리지 않는다(넣기 소리·튜토리얼이 반응하지 않게).</summary>
    public void Restore(int _amount)
    {
        _stored = Mathf.Max(0, _amount);
    }

    /// <summary>투입구를 비운다(판 초기화용).</summary>
    public void Clear()
    {
        _stored = 0;
    }
}
