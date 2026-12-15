// 엔딩 크레딧 화면. 만든 사람·출처 줄이 아래에서 위로 올라가고, 오른쪽 아래에 건너뛰기 표 수가 보인다.
// 언제 보이고 얼마나 올라갈지는 CreditsPresenter가 정한다.
public interface ICreditsView
{
    void Show();
    void Hide();

    /// <summary>0 = 첫 줄이 화면 아래, 1 = 마지막 줄(Thanks for playing)이 화면 가운데</summary>
    void SetScroll(float _progress);

    /// <summary>오른쪽 아래 "ESC 건너뛰기 표/접속자"</summary>
    void SetSkipCount(int _votes, int _players);
}
