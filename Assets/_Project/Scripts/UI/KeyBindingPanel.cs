using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using Observable = R3.Observable;

// 키 설정 화면 뷰(설정 창 프리팹 안, 메뉴 REROOT/Build Settings Panel Rows가 만든다).
// 기다리는 동안 안내가 화면을 덮어, 바꿀 키로 누른 마우스 클릭이 밑의 버튼까지 누르지 않는다.
public class KeyBindingPanel : MonoBehaviour, IKeyBindingView
{
    [Serializable]
    private struct Row
    {
        public KeyAction Action;
        public Button Button;
        public TMP_Text Label;
    }

    [SerializeField] private Row[] _rows;
    [SerializeField] private Button _resetButton;
    [SerializeField] private Button _backButton;
    [Tooltip("키를 기다리는 동안 덮는 안내")]
    [SerializeField] private GameObject _prompt;

    private readonly Subject<(KeyAction, string)> _onKeyPicked = new();
    private CancellationTokenSource _listenCts;

    public Observable<(KeyAction Action, string Path)> OnKeyPicked => _onKeyPicked;
    public Observable<Unit> OnResetClicked => _resetButton.OnClickAsObservable();
    public Observable<Unit> OnBackClicked => _backButton.OnClickAsObservable();

    public Observable<KeyAction> OnActionClicked
    {
        get
        {
            List<Observable<KeyAction>> _clicks = new();
            foreach (Row _row in _rows)
            {
                _clicks.Add(_row.Button.OnClickAsObservable().Select(_ => _row.Action));
            }

            return Observable.Merge(_clicks);
        }
    }

    public void Show()
    {
        _prompt.SetActive(false);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void SetKey(KeyAction _action, string _label)
    {
        foreach (Row _row in _rows)
        {
            if (_row.Action == _action)
            {
                _row.Label.text = _label;
            }
        }
    }

    public void Listen(KeyAction _action)
    {
        StopListening();
        _prompt.SetActive(true);
        _listenCts = new CancellationTokenSource();
        ListenAsync(_action, _listenCts.Token).Forget();
    }

    // 메뉴가 닫혀 창째로 꺼질 때도 기다리기를 끝낸다.
    private void OnDisable()
    {
        StopListening();
    }

    private void OnDestroy()
    {
        _onKeyPicked.Dispose();
    }

    private void StopListening()
    {
        _listenCts?.Cancel();
        _listenCts?.Dispose();
        _listenCts = null;
    }

    private async UniTaskVoid ListenAsync(KeyAction _action, CancellationToken _token)
    {
        InputControl _pressed = null;
        using (InputSystem.onAnyButtonPress.Call(_control => _pressed ??= IsKey(_control) ? _control : null))
        {
            await UniTask.WaitUntil(() => _pressed != null, cancellationToken: _token);
        }

        // 뗄 때까지 안내로 덮어 둔다. 먼저 걷으면 바꿀 키로 누른 클릭이 밑의 버튼을 누른다.
        await UniTask.WaitWhile(() => _pressed is ButtonControl { isPressed: true }, cancellationToken: _token);
        await UniTask.NextFrame(_token);
        _prompt.SetActive(false);
        if (_pressed != Keyboard.current?.escapeKey)
        {
            _onKeyPicked.OnNext((_action, PathOf(_pressed)));
        }
    }

    // 키보드 키와 마우스 버튼만 받는다(게임패드는 아직 안 쓴다).
    private static bool IsKey(InputControl _control) => _control.device is Keyboard or Mouse;

    private static string PathOf(InputControl _control) => $"<{(_control.device is Mouse ? "Mouse" : "Keyboard")}>/{_control.name}";
}
