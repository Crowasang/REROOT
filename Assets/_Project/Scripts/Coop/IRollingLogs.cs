using R3;

// 통나무가 구르기 시작한 순간(모든 화면). 소리가 구독한다.
public interface IRollingLogs
{
    Observable<GiantAxeLane> OnRoll { get; }
}
