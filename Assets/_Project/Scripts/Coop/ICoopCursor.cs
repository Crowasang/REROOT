using R3;

// 협동 화면의 마우스 커서 상태. ESC로 풀면 false, 다시 잠그면 true.
public interface ICoopCursor
{
    ReadOnlyReactiveProperty<bool> IsLocked { get; }
}
