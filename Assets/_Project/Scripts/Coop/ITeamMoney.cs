using R3;

// 협동 팀 돈. 호스트가 정한 값을 모든 컴퓨터가 같이 본다.
public interface ITeamMoney
{
    ReadOnlyReactiveProperty<int> Money { get; }
}
