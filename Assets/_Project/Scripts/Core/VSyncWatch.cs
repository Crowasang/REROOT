// 수직 동기화가 실제로 프레임을 막는지 지켜본다(순수).
// 수직 동기화를 켜면 유니티는 targetFrameRate를 무시한다. 그래픽 드라이버가 수직 동기화를 꺼 버리는 PC에서는 제한이 아예 없어져 CPU·GPU를 끝까지 쓴다.
public sealed class VSyncWatch
{
    // 제한보다 이만큼 빠르면 막히지 않은 것으로 본다(재는 오차는 넘긴다).
    private const double TOLERANCE = 1.25;
    // 이어서 이 횟수만큼 빨라야 고장으로 본다.
    private const int STRIKES = 2;

    private int _strikes;

    public bool IsBroken { get; private set; }

    /// <summary>잰 프레임 수를 알린다. 방금 고장으로 판단했으면 true.</summary>
    public bool Report(int _frames, double _seconds, int _limit)
    {
        if (IsBroken || _seconds <= 0.0)
        {
            return false;
        }

        _strikes = _frames / _seconds > _limit * TOLERANCE ? _strikes + 1 : 0;
        IsBroken = _strikes >= STRIKES;
        return IsBroken;
    }

    /// <summary>창이 뒤로 가는 등 이어서 잴 수 없을 때 세던 것을 버린다.</summary>
    public void Restart()
    {
        _strikes = 0;
    }
}
