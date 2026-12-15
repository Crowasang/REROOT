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

    /// <summary>오른쪽 위 튜토리얼 칸: "Tutorial 2/3", 할 일(영어, 뷰가 번역), "12 / 20  Reward 50". 숨길 때는 나머지 값을 쓰지 않는다.</summary>
    void SetTutorial(bool _isVisible, int _stepNumber, int _stepCount, string _task, int _progress, int _target, long _reward);

    /// <summary>튜토리얼 한 단계를 끝냈을 때 "+보상"을 잠깐 띄운다. _isLast면 "Tutorial complete!"도 같이.</summary>
    void ShowTutorialReward(long _reward, bool _isLast);

    /// <summary>내 플레이어가 있을 때만 HUD를 보인다.</summary>
    void SetVisible(bool _isVisible);
}
