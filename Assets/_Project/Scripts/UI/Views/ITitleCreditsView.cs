using R3;

// 메인 화면에서 여는 "만든 사람들" 창. 엔딩 크레딧과 같은 줄을 직접 굴려 본다.
public interface ITitleCreditsView
{
    Observable<Unit> OnCloseClicked { get; }

    void Show();

    void Hide();
}
