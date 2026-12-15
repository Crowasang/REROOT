using R3;
using NUnit.Framework;

// 커서·ESC 메뉴 상태: ESC로만 메뉴가 열리고, Tab 강화창 같은 창이 열려 있으면 ESC는 창이 맡는다.
public class CoopCursorStateTests
{
    private CoopCursorState _state;

    [SetUp]
    public void SetUp()
    {
        _state = new CoopCursorState();
    }

    [TearDown]
    public void TearDown()
    {
        _state.Dispose();
    }

    [Test]
    public void NoPlayer_UnlockedAndEscapeDoesNothing()
    {
        _state.PressEscape(1);

        Assert.IsFalse(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void PlayerArrives_LockedWithoutMenu()
    {
        _state.SetHasPlayer(true);

        Assert.IsTrue(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void Escape_OpensMenuAndUnlocks()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);

        Assert.IsFalse(_state.IsLocked.CurrentValue);
        Assert.IsTrue(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void EscapeAgain_ClosesMenuAndLocks()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);
        _state.PressEscape(2);

        Assert.IsTrue(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void ClickGame_ClosesMenuAndLocks()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);
        _state.ClickGame();

        Assert.IsTrue(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void OpenWindow_UnlocksWithoutMenu()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();

        Assert.IsFalse(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void OpenWindow_ClosesOpenMenu()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);
        _state.OpenWindow();

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void EscapeWhileWindowOpen_LeftToWindow()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.PressEscape(1);

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void EscapeInSameFrameWindowClosed_DoesNotOpenMenu()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.CloseWindow(5, false);
        _state.PressEscape(5);

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void EscapeAfterWindowClosedEarlier_OpensMenu()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.CloseWindow(5, false);
        _state.PressEscape(6);

        Assert.IsTrue(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void CloseWindowWithRelock_Locks()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.CloseWindow(5, true);

        Assert.IsTrue(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void CloseWindowWithoutRelock_StaysUnlocked()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.CloseWindow(5, false);

        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void ClickGameWhileWindowOpen_Ignored()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.ClickGame();

        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void CloseMenu_ClosesMenuAndLocks()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);
        _state.CloseMenu();

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
        Assert.IsTrue(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void CloseMenuWhileWindowOpen_KeepsCursorFree()
    {
        _state.SetHasPlayer(true);
        _state.OpenWindow();
        _state.CloseMenu();

        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void PlayerGone_UnlocksAndClosesMenu()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);
        _state.SetHasPlayer(false);

        Assert.IsFalse(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    // REROOT 화면처럼 스스로 닫을 수 없는 창: 그 위에서도 ESC 메뉴(나가기·설정)는 열려야 한다.
    [Test]
    public void FixedWindow_Escape_OpensMenu()
    {
        _state.SetHasPlayer(true);
        _state.OpenFixedWindow();

        _state.PressEscape(1);

        Assert.IsTrue(_state.IsMenuOpen.CurrentValue);
        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void FixedWindow_EscapeAgain_ClosesMenuAndStaysUnlocked()
    {
        _state.SetHasPlayer(true);
        _state.OpenFixedWindow();
        _state.PressEscape(1);

        _state.PressEscape(2);

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void FixedWindow_Continue_ClosesMenuAndStaysUnlocked()
    {
        _state.SetHasPlayer(true);
        _state.OpenFixedWindow();
        _state.PressEscape(1);

        _state.CloseMenu();

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void FixedWindow_ClickGame_DoesNotLock()
    {
        _state.SetHasPlayer(true);
        _state.OpenFixedWindow();

        _state.ClickGame();

        Assert.IsFalse(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void FixedWindow_Closed_RelocksAndClosesMenu()
    {
        _state.SetHasPlayer(true);
        _state.OpenFixedWindow();
        _state.PressEscape(1);

        _state.CloseWindow(2, true);

        Assert.IsTrue(_state.IsLocked.CurrentValue);
        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    }

    [Test]
    public void Blocked_EscapeDoesNotOpenMenu_RaisesBlockedEscape()
    {
        _state.SetHasPlayer(true);
        int _count = 0;
        using var _subscription = _state.OnBlockedEscape.Subscribe(_ => _count++);
        _state.SetMenuBlocked(true);

        _state.PressEscape(10);

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
        Assert.AreEqual(1, _count);
    }

    [Test]
    public void Block_ClosesOpenMenu()
    {
        _state.SetHasPlayer(true);
        _state.PressEscape(1);

        _state.SetMenuBlocked(true);

        Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
        Assert.IsTrue(_state.IsLocked.CurrentValue);
    }

    [Test]
    public void Unblock_EscapeOpensMenuAgain()
    {
        _state.SetHasPlayer(true);
        int _count = 0;
        using var _subscription = _state.OnBlockedEscape.Subscribe(_ => _count++);
        _state.SetMenuBlocked(true);
        _state.SetMenuBlocked(false);

        _state.PressEscape(10);

        Assert.IsTrue(_state.IsMenuOpen.CurrentValue);
        Assert.AreEqual(0, _count);
    }
}
