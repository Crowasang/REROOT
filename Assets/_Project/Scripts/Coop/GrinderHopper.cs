using UnityEngine;

// 분쇄기 투입구(순수 계산): 넣은 목재를 용량까지만 받고, 분쇄기가 조금씩 꺼내 간다.
public sealed class GrinderHopper
{
    private int _capacity;
    private int _stored;

    public GrinderHopper(int _capacity)
    {
        SetCapacity(_capacity);
    }

    public int Stored => _stored;
    public int Capacity => _capacity;
    public int FreeSpace => Mathf.Max(0, _capacity - _stored);

    /// <summary>용량을 바꾼다(투입구 강화). 이미 든 양은 줄이지 않는다.</summary>
    public void SetCapacity(int _capacity)
    {
        this._capacity = Mathf.Max(0, _capacity);
    }

    /// <summary>_amount만큼 넣고, 실제로 받은 양을 돌려준다(넘친 양은 넣은 쪽에 남는다).</summary>
    public int Add(int _amount)
    {
        if (_amount <= 0)
        {
            return 0;
        }

        int _accepted = Mathf.Min(_amount, FreeSpace);
        _stored += _accepted;
        return _accepted;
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
