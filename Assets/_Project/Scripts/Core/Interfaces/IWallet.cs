using R3;

// 플레이어가 가진 재화. 씬을 넘어 유지되고 저장된다.
// 목재: 나무를 베어 얻고 일반 강화에 쓴다(협동에서는 팀 골드).
// 씨앗: 유물 나무를 베면 얻고 영구 강화에 쓴다.
public interface IWallet
{
    ReadOnlyReactiveProperty<long> Wood { get; }

    ReadOnlyReactiveProperty<int> Seeds { get; }

    // 목재를 번 만큼(AddWood). 쓰거나 비운 것은 알리지 않는다. 번 양을 세는 곳이 쓴다.
    Observable<long> OnWoodEarned { get; }

    void AddWood(long _amount);

    // 모자라면 false를 돌려주고 아무것도 바꾸지 않는다.
    bool TrySpendWood(long _amount);

    // 목재를 0으로 만든다(판 초기화용).
    void ClearWood();

    void AddSeeds(int _amount);

    // 모자라면 false를 돌려주고 아무것도 바꾸지 않는다.
    bool TrySpendSeeds(int _amount);
}
