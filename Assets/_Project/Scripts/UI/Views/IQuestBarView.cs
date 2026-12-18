// 화면 위 가운데 퀘스트 칸. 키 그림 + 할 일 + (진행/목표). 무엇을 보일지는 QuestPresenter가 정한다.
public interface IQuestBarView
{
    /// <summary>지금 할 일을 보인다. 할 일이 바뀌면 칸이 살짝 튄다.</summary>
    void Show(Quest _quest);

    void Hide();

    /// <summary>팀 튜토리얼 한 단계를 끝냈을 때 "+50 gold"(+50 골드)를 칸 아래에 잠깐 띄운다.</summary>
    void ShowReward(long _reward);
}
