// 협동 화면 HUD. 팀 돈, 내 가방, 분쇄기 넣기 안내를 띄운다(참가 코드는 ESC 화면에만). 무엇을 보일지는 CoopHudPresenter가 정한다.
public interface ICoopHudView
{
    void SetMoney(long _money);

    void SetBackpack(int _count, int _capacity);

    /// <summary>가방 글자 밑의 얇은 목재 회수 막대. 회수 강화를 샀을 때만 보이고, _progress(0~1)만큼 차오르다 다 차면 목재가 나간다.</summary>
    void SetRecallBar(bool _isVisible, float _progress);

    /// <summary>분쇄기 범위 안내(Press {키} to feed).</summary>
    void SetGrindPrompt(bool _isVisible);

    /// <summary>가방이 가득 찬 채 휘둘렀을 때 화면 가운데에 잠깐 "나무를 벨 수 없다" 안내를 띄운다.</summary>
    void ShowBagFullNotice();

    /// <summary>숲을 다 베기 전에 세계수 안개 경계에 왔을 때 잠깐 "숲을 다 베야 들어갈 수 있다(남은 나무 N그루)" 안내를 띄운다.</summary>
    void ShowGateNotice(int _remaining);

    /// <summary>황금 통나무로 바로 받은 골드를 "+1.2K"처럼 잠깐 띄운다.</summary>
    void ShowGoldenLog(long _gold);

    /// <summary>내 플레이어가 있을 때만 HUD를 보인다.</summary>
    void SetVisible(bool _isVisible);
}
