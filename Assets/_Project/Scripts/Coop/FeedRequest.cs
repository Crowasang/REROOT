// 분쇄기 넣기 요청(서버, 순수). E를 누르면 켜지고(다시 눌러도 그대로), 가방이 비거나 범위를 나가면 꺼진다.
public sealed class FeedRequest
{
    public bool IsOn { get; private set; }

    /// <summary>이번 넣기에서 가장 많이 들었던 양(꺼지면 0). 넣는 속도를 이 양으로 정해야 비울수록 느려지지 않는다.</summary>
    public int Load { get; private set; }

    /// <summary>E를 눌렀을 때: 넣기를 켠다.</summary>
    public void Press()
    {
        IsOn = true;
    }

    public void Cancel()
    {
        IsOn = false;
        Load = 0;
    }

    /// <summary>이번 틱에 넣을지. 켜져 있어도 넣을 목재가 없으면 끈다(다음에 다시 눌러야 한다).</summary>
    public bool Continue(int _available)
    {
        if (!IsOn)
        {
            return false;
        }

        if (_available <= 0)
        {
            Cancel();
            return false;
        }

        if (_available > Load)
        {
            Load = _available;
        }

        return true;
    }
}
