using R3;

// 협동 팀 돈과 씨앗. 호스트가 정한 값을 모든 컴퓨터가 같이 본다.
public interface ITeamMoney
{
    ReadOnlyReactiveProperty<long> Money { get; }

    /// <summary>팀 씨앗(유물 나무를 베면 받고 씨앗 강화에 쓴다).</summary>
    ReadOnlyReactiveProperty<int> Seeds { get; }
}
