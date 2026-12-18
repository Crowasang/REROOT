using R3;

// 테스트용 유물 찾기. 찾은 수를 직접 바꾸고 발견 알림을 직접 보낸다.
public sealed class FakeRelics : IRelics
{
    public readonly ReactiveProperty<int> FoundValue = new(0);
    public readonly Subject<RelicFound> Found_ = new();
    public int TotalValue = 12;

    public ReadOnlyReactiveProperty<int> Found => FoundValue;
    public int Total => TotalValue;
    public Observable<RelicFound> OnFound => Found_;
}
