using R3;

// 협동 화면의 마우스 커서와 ESC 메뉴 상태(계산은 CoopCursorState).
public interface ICoopCursor
{
    ReadOnlyReactiveProperty<bool> IsLocked { get; }

    /// <summary>ESC로 연 메뉴(나가기·설정·참가 코드)가 열려 있는지. Tab 강화창처럼 다른 창이 커서를 푼 것은 포함하지 않는다.</summary>
    ReadOnlyReactiveProperty<bool> IsMenuOpen { get; }

    /// <summary>ESC 메뉴를 닫고 게임으로 돌아간다(Continue 버튼). 커서를 다시 잠근다.</summary>
    void CloseMenu();

    /// <summary>마우스로 누르는 창(강화창 등)을 열 때. 커서를 풀고 ESC 메뉴는 닫는다.</summary>
    void OpenWindow();

    /// <summary>스스로 닫을 수 없는 창을 열 때. 커서를 풀고, ESC 메뉴(나가기·설정)는 그 위에서 계속 열 수 있다.</summary>
    void OpenFixedWindow();

    /// <summary>그 창을 닫을 때. _relock이면 다시 잠근다(ESC로 닫을 때는 풀린 채로 둔다).</summary>
    void CloseWindow(bool _relock);

    /// <summary>ESC 메뉴를 막거나 푼다(엔딩 크레딧 중). 막는 순간 열린 메뉴는 닫힌다.</summary>
    void SetMenuBlocked(bool _isBlocked);

    /// <summary>강화창·숲 지도를 막았는지(엔딩 연출·크레딧·엔딩 창 동안). 막히면 열린 것도 닫힌다.</summary>
    ReadOnlyReactiveProperty<bool> AreWindowsBlocked { get; }

    /// <summary>강화창·숲 지도를 막거나 푼다.</summary>
    void SetWindowsBlocked(bool _isBlocked);

    /// <summary>메뉴가 막힌 동안 ESC를 눌렀을 때(크레딧 건너뛰기 표)</summary>
    Observable<Unit> OnBlockedEscape { get; }
}
