// 협동 화면 HUD. 팀 돈, 내 가방, 갈기 안내를 띄운다(참가 코드는 ESC 화면에만). 무엇을 보일지는 CoopHudPresenter가 정한다.
public interface ICoopHudView
{
    void SetMoney(int _money);

    void SetBackpack(int _count, int _capacity);

    void SetGrindPrompt(bool _isVisible);

    /// <summary>내 플레이어가 있을 때만 HUD를 보인다.</summary>
    void SetVisible(bool _isVisible);
}
