using R3;

// 길을 여는 도끼가 땅에 박히는 순간(모든 화면). 소리와 화면 흔들림이 구독한다.
public interface IGiantAxeImpacts
{
    Observable<GiantAxeLane> OnImpact { get; }
}
