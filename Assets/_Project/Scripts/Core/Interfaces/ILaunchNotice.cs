// 게임을 켤 때 한 번만 보이는 안내(번쩍임 경고)를 봤는지. 저장하지 않으므로 게임을 다시 켜면 또 보인다.
public interface ILaunchNotice
{
    bool IsAcknowledged { get; }

    /// <summary>안내를 봤다고 적는다. 게임을 끌 때까지 다시 보이지 않는다.</summary>
    void Acknowledge();
}
