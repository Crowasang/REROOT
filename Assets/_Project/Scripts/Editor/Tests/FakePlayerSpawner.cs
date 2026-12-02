using R3;

// 플레이어 스포너 가짜. Player 값을 바깥에서 바꾼다.
internal sealed class FakePlayerSpawner : IPlayerSpawner
{
    public readonly ReactiveProperty<IPlayerControl> PlayerValue = new(null);

    public ReadOnlyReactiveProperty<IPlayerControl> Player => PlayerValue;

    public void Spawn()
    {
    }

    public void MoveToSpawnPoint()
    {
    }
}
