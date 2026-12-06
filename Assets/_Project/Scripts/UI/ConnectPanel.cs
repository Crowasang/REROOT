using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using VContainer;

// 메인 화면의 협동 접속 창 뷰(메뉴 REROOT/Build Title Scene이 만든다). Host·Join·Back 버튼과 참가 코드 칸, 안내 문구 한 줄. 무엇을 할지는 ConnectPresenter가 정한다.
public class ConnectPanel : MonoBehaviour, IConnectView
{
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _joinButton;
    [Tooltip("접속을 멈추고 창을 닫는 버튼")]
    [SerializeField] private Button _backButton;
    [FormerlySerializedAs("_addressInput")]
    [SerializeField] private TMP_InputField _codeInput;
    [SerializeField] private TMP_Text _messageText;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private string _messageEnglish = string.Empty;

    public Observable<Unit> OnHostClicked => _hostButton.OnClickAsObservable();
    public Observable<string> OnJoinClicked => _joinButton.OnClickAsObservable().Select(_ => _codeInput.text);
    public Observable<Unit> OnBackClicked => _backButton != null ? _backButton.OnClickAsObservable() : Observable.Empty<Unit>();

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

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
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
