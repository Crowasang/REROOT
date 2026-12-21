// 남은 나무 수 HUD와 숲 진행 알림
public interface ITreeCountView
{
    void SetTrees(int _felled, int _total);

    /// <summary>숲을 _percent%까지 벴다고 화면 가운데에 잠깐 알린다.</summary>
    void ShowClearedNotice(int _percent);
}
