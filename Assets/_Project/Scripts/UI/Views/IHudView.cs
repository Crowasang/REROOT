using R3;

// 세션 중 화면 위에 늘 떠 있는 정보(남은 시간, 재화)와 일시정지 버튼
public interface IHudView
{
    Observable<Unit> OnPauseClicked { get; }

    // 세션 중에만 보인다. 결과·강화 화면에서는 숨겨서 그 화면의 제목·재화와 겹치지 않게 한다.
    void Show();

    void Hide();

    // ratio: 시작 시간 대비 남은 시간(0~1)
    void SetTime(float _ratio, int _seconds);

    void SetWood(int _wood);
}
