// 협동 화면 HUD. 팀 돈, 내 가방, 갈기 안내, 방 참가 코드를 띄운다. 무엇을 보일지는 CoopHudPresenter가 정한다.
public interface ICoopHudView
{
    void SetMoney(int _money);

    void SetBackpack(int _count, int _capacity);

    void SetGrindPrompt(bool _isVisible);

    /// <summary>친구에게 알려 줄 참가 코드. 빈 문자열이면 숨긴다.</summary>
    void SetJoinCode(string _code);

    /// <summary>내 플레이어가 있을 때만 HUD를 보인다.</summary>
    void SetVisible(bool _isVisible);
}
