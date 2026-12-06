using R3;

// 협동 화면의 마우스 커서 상태. ESC로 풀면 false, 다시 잠그면 true.
public interface ICoopCursor
{
    ReadOnlyReactiveProperty<bool> IsLocked { get; }

    /// <summary>커서를 잠근다(창을 닫고 게임으로 돌아갈 때). 내 플레이어가 없으면 무시한다.</summary>
    void Lock();

    /// <summary>커서를 푼다(강화창처럼 마우스로 누르는 창을 열 때).</summary>
    void Unlock();
}
