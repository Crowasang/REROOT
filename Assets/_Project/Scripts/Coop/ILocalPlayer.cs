using R3;

// 이 컴퓨터의 내 플레이어. 접속해 내 플레이어가 생기면 값이 들어가고, 사라지면 null이 된다.
public interface ILocalPlayer
{
    ReadOnlyReactiveProperty<CoopPlayer> Player { get; }
}
