using R3;

// 메인 화면(TitleScene)의 메뉴. 누른 버튼만 알리고, 저장된 숲의 요약을 보여 준다.
// 이어하기·처음부터·참가하기는 ConnectPresenter가, 설정·만든 사람들·종료는 TitlePresenter가 맡는다.
public interface ITitleView
{
    /// <summary>이어하기(저장된 숲으로 방 열기). 저장이 있을 때만 보인다.</summary>
    Observable<Unit> OnContinueClicked { get; }

    Observable<Unit> OnNewGameClicked { get; }

    Observable<Unit> OnJoinClicked { get; }

    Observable<Unit> OnSettingsClicked { get; }

    Observable<Unit> OnCreditsClicked { get; }

    Observable<Unit> OnQuitClicked { get; }

    /// <summary>이어하기 버튼에 저장된 숲의 요약을 보여 준다. null이면 이어하기 버튼을 숨긴다.</summary>
    void SetSave(TitleSaveSummary _save);
}
