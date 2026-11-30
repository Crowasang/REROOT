using R3;

// 엔딩 화면. 숲으로 돌아가기와 게임 끄기 버튼만 알린다.
public interface IEndingView
{
    Observable<Unit> OnBackClicked { get; }

    Observable<Unit> OnQuitClicked { get; }
}
