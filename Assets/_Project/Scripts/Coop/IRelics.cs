using R3;

// 유물 나무 찾기(모든 화면). 찾은 수는 저장하지 않고 숲의 쓰러짐 상태에서 센다.
public interface IRelics
{
    /// <summary>이번 숲에서 찾은(쓰러진) 유물 수</summary>
    ReadOnlyReactiveProperty<int> Found { get; }

    /// <summary>이번 숲의 유물 수</summary>
    int Total { get; }

    /// <summary>유물이 쓰러지는 순간. 저장·스냅샷으로 맞출 때는 오지 않는다.</summary>
    Observable<RelicFound> OnFound { get; }
}
