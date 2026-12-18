using R3;

// 로딩 화면을 열고 닫는 쪽(Root의 로딩 화면 프레젠터)이 쓴다.
public interface ILoadingGate
{
    ReadOnlyReactiveProperty<bool> IsVisible { get; }

    /// <summary>접속됐을 때 연다. 전에 받은 준비 알림은 지운다.</summary>
    void Begin();

    /// <summary>끊기면 닫는다.</summary>
    void Cancel();
}
