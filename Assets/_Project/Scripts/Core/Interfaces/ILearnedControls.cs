using R3;

// 이 컴퓨터의 플레이어가 이미 익힌 조작(저장된다). 퀘스트 칸이 움직이기·베기·숲 지도 키를 처음 한 번만 알려 주는 데 쓴다.
public interface ILearnedControls
{
    ReadOnlyReactiveProperty<bool> HasMoved { get; }
    ReadOnlyReactiveProperty<bool> HasSwung { get; }
    ReadOnlyReactiveProperty<bool> HasOpenedMap { get; }

    void MarkMoved();

    void MarkSwung();

    void MarkMapOpened();

    /// <summary>처음부터 다시 알려 준다(타이틀의 New Game).</summary>
    void Reset();
}
