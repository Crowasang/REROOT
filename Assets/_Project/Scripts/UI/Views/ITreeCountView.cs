// 협동 HUD의 나무 수(지금 숲에서 벤 수 / 전체 수)를 그리는 화면.
public interface ITreeCountView
{
    void SetTrees(int _felled, int _total);
}
