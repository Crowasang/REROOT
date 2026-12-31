using R3;

// 조작마다 지금 쓰는 키(Input System 경로, 예: <Keyboard>/w). 저장 대상이다.
// 키를 쓰는 쪽은 Version을 구독해 바뀔 때마다 PathOf를 다시 읽는다.
public interface IKeyBindings
{
    /// <summary>키가 바뀔 때마다 1씩 커진다. 구독하면 지금 값부터 온다.</summary>
    ReadOnlyReactiveProperty<int> Version { get; }

    string PathOf(KeyAction _action);

    /// <summary>키를 바꾼다. 다른 조작이 쓰던 키면 둘을 맞바꾼다. 쓸 수 없는 키(ESC, 빈 값)는 무시한다.</summary>
    void Rebind(KeyAction _action, string _path);

    /// <summary>모든 키를 처음 값으로 돌린다.</summary>
    void Reset();
}
