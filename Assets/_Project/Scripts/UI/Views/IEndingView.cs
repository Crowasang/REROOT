using R3;

// 엔딩 창(100만 그루를 다 벴을 때). 걸린 플레이 시간·REROOT 횟수를 보이고, 계속하기·타이틀로 버튼을 알린다.
// 언제 열지는 EndingPresenter가 정한다.
public interface IEndingView
{
    Observable<Unit> OnTitleClicked { get; }
    Observable<Unit> OnContinueClicked { get; }
    void Show();
    void Hide();
    void SetStats(double _playSeconds, int _rerootCount);
}
