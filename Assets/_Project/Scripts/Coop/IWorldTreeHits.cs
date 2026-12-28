using R3;

// 세계수가 맞은 정도(WorldTreeSync). 모든 컴퓨터에서 같고, 늦게 들어온 사람도 지금 비율을 받는다.
public interface IWorldTreeHits
{
    /// <summary>쓰러지기까지 맞은 비율(0~1).</summary>
    ReadOnlyReactiveProperty<float> Ratio { get; }

    Observable<WorldTreeHit> OnHit { get; }
}
