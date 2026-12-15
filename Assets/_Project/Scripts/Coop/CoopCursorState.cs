using System;
using R3;

// 협동 화면의 커서 잠금과 ESC 메뉴 상태 계산(순수). 입력은 CoopCursorLock이 받아 넘긴다.
// - ESC: 메뉴를 열고(커서 풀기) 다시 누르면 닫는다(커서 잠그기).
// - Tab 강화창 같은 창: 열면 커서만 풀고 메뉴는 닫는다. 창이 열려 있는 동안의 ESC는 창이 닫기로 쓴다.
//   창과 이 클래스가 같은 ESC를 받는 순서는 정해져 있지 않으므로, 창이 닫힌 그 프레임의 ESC도 무시한다.
// - REROOT 화면처럼 스스로 닫을 수 없는 창(OpenFixedWindow): 그 위에서도 ESC로 메뉴를 열고 닫는다(나가기·설정). 메뉴를 닫으면 창으로 돌아갈 뿐 잠그지 않는다.
// - 메뉴 막기(엔딩 크레딧 중): ESC가 메뉴를 열지 않고 OnBlockedEscape만 낸다(건너뛰기 표).
public sealed class CoopCursorState : IDisposable
{
    private readonly ReactiveProperty<bool> _isLocked = new(false);
    private readonly ReactiveProperty<bool> _isMenuOpen = new(false);
    private readonly Subject<Unit> _blockedEscape = new();
    private bool _hasPlayer;
    private bool _isWindowOpen;
    private bool _isWindowFixed;
    private bool _isMenuBlocked;
    private int _windowClosedFrame = -1;

    public ReadOnlyReactiveProperty<bool> IsLocked => _isLocked;

    public ReadOnlyReactiveProperty<bool> IsMenuOpen => _isMenuOpen;

    /// <summary>메뉴가 막힌 동안 ESC를 눌렀을 때</summary>
    public Observable<Unit> OnBlockedEscape => _blockedEscape;

    /// <summary>ESC 메뉴를 막거나 푼다. 막는 순간 열려 있던 메뉴는 닫는다.</summary>
    public void SetMenuBlocked(bool _isBlocked)
    {
        _isMenuBlocked = _isBlocked;
        if (_isBlocked)
        {
            CloseMenu();
        }
    }

    /// <summary>내 플레이어가 생기면 잠그고, 없어지면 풀고 메뉴·창 상태를 지운다.</summary>
    public void SetHasPlayer(bool _hasPlayer)
    {
        this._hasPlayer = _hasPlayer;
        _isWindowOpen = false;
        _isWindowFixed = false;
        Set(_hasPlayer, false);
    }

    public void PressEscape(int _frame)
    {
        if (!_hasPlayer || (_isWindowOpen && !_isWindowFixed) || _frame == _windowClosedFrame)
        {
            return;
        }

        if (_isMenuBlocked)
        {
            _blockedEscape.OnNext(Unit.Default);
            return;
        }

        bool _open = !_isMenuOpen.Value;
        Set(!_open && !_isWindowFixed, _open);
    }

    /// <summary>UI가 아닌 게임 화면을 클릭했을 때. 메뉴를 닫고 다시 잠근다.</summary>
    public void ClickGame()
    {
        if (!_hasPlayer || _isWindowOpen)
        {
            return;
        }

        Set(true, false);
    }

    /// <summary>메뉴의 Continue 버튼. 메뉴가 열려 있으면 닫고 다시 잠근다.</summary>
    public void CloseMenu()
    {
        if (!_isMenuOpen.Value)
        {
            return;
        }

        Set(!_isWindowFixed, false);
    }

    public void OpenWindow()
    {
        if (!_hasPlayer)
        {
            return;
        }

        _isWindowOpen = true;
        _isWindowFixed = false;
        Set(false, false);
    }

    /// <summary>스스로 닫을 수 없는 창(REROOT 화면). 커서를 풀고, ESC 메뉴는 그 위에서 계속 열 수 있다.</summary>
    public void OpenFixedWindow()
    {
        if (!_hasPlayer)
        {
            return;
        }

        _isWindowOpen = true;
        _isWindowFixed = true;
        Set(false, false);
    }

    public void CloseWindow(int _frame, bool _relock)
    {
        if (!_isWindowOpen)
        {
            return;
        }

        _isWindowOpen = false;
        _isWindowFixed = false;
        _windowClosedFrame = _frame;
        if (_relock)
        {
            Set(true, false);
        }
    }

    public void Dispose()
    {
        _isLocked.Dispose();
        _isMenuOpen.Dispose();
        _blockedEscape.Dispose();
    }

    private void Set(bool _locked, bool _menuOpen)
    {
        _isLocked.Value = _locked;
        _isMenuOpen.Value = _menuOpen;
    }
}
