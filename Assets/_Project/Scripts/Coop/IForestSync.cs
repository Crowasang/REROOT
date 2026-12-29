using R3;

// 이 컴퓨터의 숲이 서버와 맞춰졌는지(호스트는 숲을 깔면, 참가자는 서버 스냅샷을 받으면 true).
public interface IForestSync
{
    ReadOnlyReactiveProperty<bool> IsSynced { get; }
}
