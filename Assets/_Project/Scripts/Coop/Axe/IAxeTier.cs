using R3;

// 지금 손에 든 도끼 모델 번호(AxeSkinSettings.Skins). 모든 컴퓨터가 각자 동기화된 강화 레벨로 계산한다.
public interface IAxeTier
{
    ReadOnlyReactiveProperty<int> Index { get; }
}
