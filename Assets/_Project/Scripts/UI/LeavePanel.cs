using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 협동 ESC 메뉴 뷰(화면 가운데 창). 계속하기·설정·나가기 버튼과 참가 코드 줄(가린 코드, Show/Hide, Copy).
// 방송 화면에 코드가 새지 않도록 열 때마다 코드는 가려진 채로 시작하고, Copy는 가린 채로도 진짜 코드를 복사한다.
// 복사하면 버튼 글자가 "Copied"로 바뀌어 눌린 것을 알려 주고, 메뉴를 다시 열면 "Copy"로 돌아간다.
public class LeavePanel : MonoBehaviour, ILeaveView
{
    public const string JOIN_CODE_FORMAT = "Code: {0}";
    public const string SHOW = "Show";
    public const string HIDE = "Hide";
    public const string COPY = "Copy";
    public const string COPIED = "Copied";

    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _leaveButton;
    [SerializeField] private Button _settingsButton;
    [Header("참가 코드 줄")]
    [Tooltip("코드가 없으면(참가자, 접속 전) 통째로 숨기는 줄")]
    [SerializeField] private GameObject _joinCodeRow;
    [SerializeField] private TMP_Text _joinCodeText;
    [SerializeField] private Button _revealButton;
    [SerializeField] private TMP_Text _revealButtonText;
    [SerializeField] private Button _copyButton;
    [SerializeField] private TMP_Text _copyButtonText;

    private ILocalizationService _localization;
    private readonly CompositeDisposable _disposables = new();
    private string _joinCode = string.Empty;
    private bool _isRevealed;
    private bool _isCopied;

    public Observable<Unit> OnContinueClicked => _continueButton.OnClickAsObservable();

    public Observable<Unit> OnLeaveClicked => _leaveButton.OnClickAsObservable();

    public Observable<Unit> OnSettingsClicked => _settingsButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _localization.Language.Subscribe(_ => Refresh()).AddTo(_disposables);

        _revealButton.OnClickAsObservable().Subscribe(_ =>
        {
            _isRevealed = !_isRevealed;
            Refresh();
        }).AddTo(_disposables);

        _copyButton.OnClickAsObservable().Subscribe(_ =>
        {
            GUIUtility.systemCopyBuffer = _joinCode;
            _isCopied = true;
            Refresh();
        }).AddTo(_disposables);
    }

    public void SetVisible(bool _isVisible)
    {
        // 열 때마다 다시 가리고 복사 표시를 지운다.
        if (_isVisible)
        {
            _isRevealed = false;
            _isCopied = false;
            Refresh();
        }

        gameObject.SetActive(_isVisible);
    }

    public void SetJoinCode(string _code)
    {
        _joinCode = _code ?? string.Empty;
        Refresh();
    }

    private void Refresh()
    {
        if (_localization == null)
        {
            return;
        }

        _joinCodeRow.SetActive(_joinCode.Length > 0);
        _joinCodeText.text = _localization.Format(JOIN_CODE_FORMAT, JoinCodeDisplay.Format(_joinCode, _isRevealed));
        _revealButtonText.text = _localization.Text(_isRevealed ? HIDE : SHOW);
        _copyButtonText.text = _localization.Text(_isCopied ? COPIED : COPY);
    }

    private void OnDestroy()
    {
        _disposables.Dispose();
    }
}
