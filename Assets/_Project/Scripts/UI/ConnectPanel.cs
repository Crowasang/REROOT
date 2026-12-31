using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using VContainer;

// 메인 화면 위에 뜨는 접속 창 뷰(메뉴 REROOT/Build Title Scene이 만든다). 참가 코드 칸과 Join, 안내 문구 한 줄, Back,
// 그리고 처음부터 확인 창. 어떤 창을 보일지는 ConnectPresenter가 정한다.
public class ConnectPanel : MonoBehaviour, IConnectView
{
    [Tooltip("안내 문구와 Back이 든 창")]
    [SerializeField] private GameObject _card;
    [Tooltip("참가 코드 줄(제목, 코드 칸, Join). 안내만 보일 때는 숨긴다")]
    [SerializeField] private GameObject _joinGroup;
    [SerializeField] private Button _joinButton;
    [Tooltip("접속을 멈추고 창을 닫는 버튼")]
    [SerializeField] private Button _backButton;
    [FormerlySerializedAs("_addressInput")]
    [SerializeField] private TMP_InputField _codeInput;
    [SerializeField] private TMP_Text _messageText;
    [Header("처음부터 확인 창")]
    [SerializeField] private GameObject _confirmWindow;
    [SerializeField] private Button _confirmStartButton;
    [SerializeField] private Button _confirmCancelButton;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private string _messageEnglish = string.Empty;

    public Observable<string> OnJoinClicked => _joinButton.OnClickAsObservable().Select(_ => _codeInput.text);
    public Observable<Unit> OnBackClicked => _backButton.OnClickAsObservable();
    public Observable<Unit> OnNewGameConfirmed => _confirmStartButton.OnClickAsObservable();
    public Observable<Unit> OnNewGameCancelled => _confirmCancelButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        // 언어가 바뀌면 띄워 둔 안내 문구도 다시 번역한다.
        _languageSubscription = _localization.Language.Subscribe(_ => RefreshMessage());
    }

    public void ShowMessage(string _english)
    {
        _messageEnglish = _english ?? string.Empty;
        RefreshMessage();
    }

    public void ShowJoin()
    {
        Open(_isCard: true, _isJoin: true);
    }

    public void ShowStatus()
    {
        Open(_isCard: true, _isJoin: false);
    }

    public void ShowNewGameConfirm()
    {
        Open(_isCard: false, _isJoin: false);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Open(bool _isCard, bool _isJoin)
    {
        _card.SetActive(_isCard);
        _joinGroup.SetActive(_isJoin);
        _confirmWindow.SetActive(!_isCard);
        gameObject.SetActive(true);
    }

    private void RefreshMessage()
    {
        bool _translate = _messageEnglish.Length > 0 && _localization != null;
        _messageText.text = _translate ? _localization.Text(_messageEnglish) : _messageEnglish;
    }

    private void OnDestroy()
    {
        _languageSubscription?.Dispose();
    }
}
