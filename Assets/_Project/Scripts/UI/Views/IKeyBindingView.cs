using R3;

// 키 설정 화면(설정 창 위에 덮어 뜬다). 바꿀 조작을 누르면 다음에 누르는 키를 기다린다.
public interface IKeyBindingView
{
    // 바꿀 조작의 버튼을 눌렀다
    Observable<KeyAction> OnActionClicked { get; }

    // 기다리는 동안 누른 키. ESC면 오지 않고 기다리기만 끝난다.
    Observable<(KeyAction Action, string Path)> OnKeyPicked { get; }

    Observable<Unit> OnResetClicked { get; }

    Observable<Unit> OnBackClicked { get; }

    void Show();

    void Hide();

    // 다음에 누르는 키 하나를 기다린다("키를 누르세요" 안내가 뜬다).
    void Listen(KeyAction _action);

    void SetKey(KeyAction _action, string _label);
}
