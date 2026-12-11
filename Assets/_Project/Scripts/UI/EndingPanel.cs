using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 엔딩 창 뷰. 화면 가득 어두운 배경 위에 엔딩 문구, 걸린 플레이 시간, REROOT 횟수, 계속하기·타이틀로 버튼을 그린다.
// 언제 열지는 EndingPresenter가 정한다.
public class EndingPanel : MonoBehaviour, IEndingView
{
    private const string TIME_FORMAT = "Play time {0}";
    private const string REROOT_FORMAT = "Rebirths {0}";

    [SerializeField] private GameObject _window;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 1.2f;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _rerootText;
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _titleButton;

    private ILocalizationService _localization;
    private double _playSeconds;
    private int _rerootCount;

    public Observable<Unit> OnTitleClicked => _titleButton.OnClickAsObservable();
    public Observable<Unit> OnContinueClicked => _continueButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _localization.Language.Subscribe(_ => RefreshTexts()).AddTo(this);
    }

    private void OnDisable()
    {
        _canvasGroup.DOKill();
    }

    public void Show()
    {
        _window.SetActive(true);
        _canvasGroup.DOKill();
        _canvasGroup.alpha = 0f;
        _canvasGroup.DOFade(1f, _fadeDuration);
    }

    public void Hide()
    {
        // 씬이 내려가며 이미 파괴된 뒤에 불릴 수 있다.
        if (this == null)
        {
            return;
        }

        _canvasGroup.DOKill();
        _window.SetActive(false);
    }

    public void SetStats(double _playSeconds, int _rerootCount)
    {
        this._playSeconds = _playSeconds;
        this._rerootCount = _rerootCount;
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        _timeText.text = Format(TIME_FORMAT, PlayTimeFormat.Format(_playSeconds));
        _rerootText.text = Format(REROOT_FORMAT, _rerootCount.ToString());
    }

    private string Format(string _english, string _value)
    {
        return _localization != null ? _localization.Format(_english, _value) : string.Format(_english, _value);
    }
}
