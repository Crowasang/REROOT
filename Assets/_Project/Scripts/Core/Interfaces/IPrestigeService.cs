using R3;

// 환생. 이번 회차에 번 목재가 조건을 채우면 목재와 일반 강화를 초기화하고 세계수의 씨앗을 준다.
// 씨앗으로 산 영구 강화와 환생 횟수, 누적 기록은 남는다.
public interface IPrestigeService
{
    ReadOnlyReactiveProperty<int> PrestigeCount { get; }

    // 이번 회차(지난 환생 뒤)에 번 목재. 쓴 목재는 빼지 않는다.
    ReadOnlyReactiveProperty<int> RunWoodEarned { get; }

    // 다음 환생에 필요한 목재
    int RequiredWood { get; }

    int MaxPrestiges { get; }

    // 최대 횟수까지 다 했으면 true
    bool IsMaxed { get; }

    // 환생 횟수에 따른 공격력 배율(0회 ×1). StatService가 공격력에 곱한다.
    float DamageMultiplier { get; }

    // 다음 환생에 필요한 스테이지를 열었는지(해금 강화를 샀는지). 횟수마다 더 깊은 스테이지가 필요하다. 조건이 없으면 true.
    bool IsStageReached { get; }

    // 다음 환생에 필요한 스테이지 이름(해금 강화의 표시 이름). 조건이 없으면 null.
    string RequiredStageName { get; }

    bool CanPrestige { get; }

    // 조건이 안 되면 false를 돌려주고 아무것도 바꾸지 않는다.
    bool TryPrestige();
}
