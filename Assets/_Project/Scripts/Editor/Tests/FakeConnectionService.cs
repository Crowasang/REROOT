using R3;

// 실제로 접속하지 않고, 테스트가 접속·끊김을 직접 일으킨다.
internal sealed class FakeConnectionService : IConnectionService
{
    public readonly Subject<Unit> Connected = new();
    public readonly Subject<string> Disconnected = new();

    public Observable<Unit> OnConnected => Connected;
    public Observable<string> OnDisconnected => Disconnected;
    public ReadOnlyReactiveProperty<string> JoinCode { get; } = new ReactiveProperty<string>(string.Empty);
    public bool IsHost { get; set; }

    public void StartHost()
    {
    }

    public void StartClient(string _input)
    {
    }

    public void Shutdown()
    {
    }
}
