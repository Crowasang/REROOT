// 켤 때 안내를 봤는지 기억한다(Root). 게임하다 메인 화면으로 돌아왔을 때 또 뜨지 않게 씬을 넘어 산다.
public sealed class LaunchNotice : ILaunchNotice
{
    public bool IsAcknowledged { get; private set; }

    public void Acknowledge()
    {
        IsAcknowledged = true;
    }
}
