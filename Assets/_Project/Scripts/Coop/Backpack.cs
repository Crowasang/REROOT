using UnityEngine;

// 플레이어 개인 가방의 순수 계산. 목재 양(조각 수가 아니라 양)을 센다. 네트워크는 PlayerBackpack이 맡는다.
public sealed class Backpack
{
    public Backpack(int _capacity)
    {
        Capacity = Mathf.Max(0, _capacity);
    }

    public int Count { get; private set; }
    public int Capacity { get; private set; }
    public bool IsFull => Count >= Capacity;

    /// <summary>담을 수 있는 만큼만 담고 실제로 담은 양을 돌려준다. 음수는 무시한다.</summary>
    public int TryAdd(int _amount)
    {
        int _added = Mathf.Clamp(_amount, 0, Mathf.Max(0, Capacity - Count));
        Count += _added;
        return _added;
    }

    /// <summary>용량을 넘어도 전부 담고 담은 양을 돌려준다(나무를 쓰러뜨린 사람에게 주는 목재: 바닥에 떨구지 않는다). 음수는 무시한다.</summary>
    public int AddAll(int _amount)
    {
        int _added = Mathf.Max(0, _amount);
        Count += _added;
        return _added;
    }

    /// <summary>전부 꺼내고 꺼낸 양을 돌려준다(가방은 0이 된다).</summary>
    public int TakeAll()
    {
        int _taken = Count;
        Count = 0;
        return _taken;
    }

    /// <summary>들어 있는 양까지만 꺼내고 실제로 꺼낸 양을 돌려준다. 음수는 무시한다.</summary>
    public int Take(int _amount)
    {
        int _taken = Mathf.Clamp(_amount, 0, Count);
        Count -= _taken;
        return _taken;
    }

    /// <summary>용량을 바꾼다. 줄여서 들어 있는 양보다 작아져도 목재는 지우지 않고 더 담지 못할 뿐이다.</summary>
    public void SetCapacity(int _capacity)
    {
        Capacity = Mathf.Max(0, _capacity);
    }
}
