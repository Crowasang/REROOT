using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using VContainer.Unity;

// 마우스 커서 잠금과 ESC 메뉴. 입력을 받아 CoopCursorState에 넘기고, 그 결과대로 커서를 잠그거나 푼다.
// 내 플레이어가 있으면 잠그고, ESC로 메뉴를 열고 닫으며, 게임 화면(UI 밖)을 왼쪽 클릭했다 떼면 다시 잠근다.
// 접속 화면은 내 플레이어가 없을 때(접속 전, 끊김)만 보이므로 그때는 늘 풀려 있다.
public sealed class CoopCursorLock : ICoopCursor, IStartable, IDisposable
{
    private readonly ILocalPlayer _localPlayer;
    private readonly CompositeDisposable _disposables = new();
    private readonly CoopCursorState _state = new();
    // 플레이어 입력(PlayerInputAction)과 따로 둔다: 커서는 내 플레이어 입력이 켜지기 전·꺼진 뒤에도 다뤄야 한다.
    private readonly InputAction _escapeAction = new("CoopMenu", InputActionType.Button, "<Keyboard>/escape");
    private readonly InputAction _relockAction = new("RelockCursor", InputActionType.Button, "<Mouse>/leftButton");

    private readonly List<RaycastResult> _raycastResults = new();
    private PointerEventData _pointerData;
    private readonly ReactiveProperty<bool> _areWindowsBlocked = new(false);

    public ReadOnlyReactiveProperty<bool> IsLocked => _state.IsLocked;

    public ReadOnlyReactiveProperty<bool> IsMenuOpen => _state.IsMenuOpen;

    public Observable<Unit> OnBlockedEscape => _state.OnBlockedEscape;

    public ReadOnlyReactiveProperty<bool> AreWindowsBlocked => _areWindowsBlocked;

    public CoopCursorLock(ILocalPlayer _localPlayer)
    {
        this._localPlayer = _localPlayer;
    }

    public void Start()
    {
        _escapeAction.performed += HandleEscape;
        // 버튼을 뗄 때(canceled) 잠근다. 누르는 순간에는 아직 풀려 있으므로 같은 클릭이 베기(FirstPersonAttack)로 이어지지 않는다.
        _relockAction.canceled += HandleRelock;
        _escapeAction.Enable();
        _relockAction.Enable();

        _state.IsLocked.Subscribe(ApplyLock).AddTo(_disposables);
        _localPlayer.Player.Subscribe(_player => _state.SetHasPlayer(_player != null)).AddTo(_disposables);
    }

    public void Dispose()
    {
        _escapeAction.performed -= HandleEscape;
        _relockAction.canceled -= HandleRelock;
        _escapeAction.Dispose();
        _relockAction.Dispose();
        _disposables.Dispose();
        ApplyLock(false);
        _state.Dispose();
        _areWindowsBlocked.Dispose();
    }

    public void CloseMenu()
    {
        _state.CloseMenu();
    }

    public void SetMenuBlocked(bool _isBlocked)
    {
        _state.SetMenuBlocked(_isBlocked);
    }

    public void SetWindowsBlocked(bool _isBlocked)
    {
        _areWindowsBlocked.Value = _isBlocked;
    }

    public void OpenWindow()
    {
        _state.OpenWindow();
    }

    public void OpenFixedWindow()
    {
        _state.OpenFixedWindow();
    }

    public void CloseWindow(bool _relock)
    {
        _state.CloseWindow(Time.frameCount, _relock);
    }

    private void HandleEscape(InputAction.CallbackContext _context)
    {
        _state.PressEscape(Time.frameCount);
    }

    private void HandleRelock(InputAction.CallbackContext _context)
    {
        // 버튼(나가기 등)을 누른 클릭은 다시 잠그지 않는다. 안 그러면 버튼이 눌리기 전에 숨겨진다.
        if (!IsPointerOverUi())
        {
            _state.ClickGame();
        }
    }

    // 입력 콜백 안에서는 IsPointerOverGameObject가 지난 프레임 상태를 보므로, 지금 마우스 위치로 직접 UI 레이캐스트를 한다.
    // 콜백은 EventSystem이 이번 프레임의 클릭을 처리하기 전에 불리므로 눌린 버튼은 아직 살아 있다.
    private bool IsPointerOverUi()
    {
        EventSystem _eventSystem = EventSystem.current;
        Mouse _mouse = Mouse.current;
        if (_eventSystem == null || _mouse == null)
        {
            return false;
        }

        _pointerData ??= new PointerEventData(_eventSystem);
        _pointerData.position = _mouse.position.ReadValue();
        _raycastResults.Clear();
        _eventSystem.RaycastAll(_pointerData, _raycastResults);
        return _raycastResults.Count > 0;
    }

    private static void ApplyLock(bool _locked)
    {
        Cursor.lockState = _locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !_locked;
    }
}
