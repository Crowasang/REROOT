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

    // 카탈로그의 모든 스테이지(잠긴 것 포함, 해금 순서). 스테이지 목록 창이 쓴다.
    System.Collections.Generic.IReadOnlyList<StageData> Stages { get; }

    bool IsUnlocked(StageData _stage);

    // 열린 스테이지로 바로 옮긴다. 잠겼거나 null이면 아무것도 하지 않는다.
    void Select(StageData _stage);
}
