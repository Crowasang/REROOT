using R3;

// 메인 화면(TitleScene). 협동 플레이·설정·종료 버튼만 알린다. 무엇을 할지는 TitlePresenter가 정한다.
public interface ITitleView
{
    Observable<Unit> OnCoopClicked { get; }

    Observable<Unit> OnSettingsClicked { get; }

    Observable<Unit> OnQuitClicked { get; }
}
