// 협동 화면 HUD. 팀 돈, 내 가방, 분쇄기 넣기 안내를 띄운다(참가 코드는 ESC 화면에만). 무엇을 보일지는 CoopHudPresenter가 정한다.
public interface ICoopHudView
{
    void SetMoney(long _money);

    void SetBackpack(int _count, int _capacity);

    /// <summary>분쇄기 범위 안내(Press E to feed).</summary>
    void SetGrindPrompt(bool _isVisible);

    /// <summary>목재 순간이동(Q). 열렸을 때만 보인다. _secondsLeft가 0이면 "Q Warp", 아니면 남은 초.</summary>
    void SetWarp(bool _isVisible, int _secondsLeft);

    /// <summary>가방이 가득 찬 채 휘둘렀을 때 화면 가운데에 잠깐 "나무를 벨 수 없다" 안내를 띄운다.</summary>
    void ShowBagFullNotice();

    /// <summary>숲을 다 베기 전에 세계수 안개 경계에 왔을 때 잠깐 "숲을 다 베야 들어갈 수 있다(남은 나무 N그루)" 안내를 띄운다.</summary>
    void ShowGateNotice(int _remaining);

    /// <summary>내 플레이어가 있을 때만 HUD를 보인다.</summary>
    void SetVisible(bool _isVisible);
}
