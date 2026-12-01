using R3;

// 열린 스테이지 중 다음 세션에 들어갈 스테이지를 고른다. 해금은 스테이지의 해금 강화를 샀는지로 정한다.
public interface IStageService
{
    // 다음 세션에 깔 스테이지. 새 스테이지가 열리면 그 스테이지로 바뀐다.
    ReadOnlyReactiveProperty<StageData> Selected { get; }

    // 열린 스테이지 중 앞·뒤로 옮길 수 있는지
    bool HasPrevious { get; }

    bool HasNext { get; }

    void SelectPrevious();

    void SelectNext();
}
