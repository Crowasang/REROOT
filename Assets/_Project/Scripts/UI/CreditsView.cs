using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 엔딩 크레딧 뷰. 투명한 화면 위로 줄 묶음(_content)을 올려 연출 카메라의 초록 숲이 뒤에 보이게 한다.
// 줄 묶음은 위쪽 가운데가 기준점이라 0이면 화면 아래에 숨고, 1이면 마지막 줄 가운데가 화면 가운데에 온다.
public class CreditsView : MonoBehaviour, ICreditsView
{
    private const string SKIP_FORMAT = "ESC to skip {0}/{1}";

    [SerializeField] private GameObject _window;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 1f;
    [SerializeField] private RectTransform _screen;
    [SerializeField] private RectTransform _content;
    [SerializeField] private RectTransform _lastLine;
    [SerializeField] private TMP_Text _skipText;

    private ILocalizationService _localization;
    private int _votes;
    private int _players;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _localization.Language.Subscribe(_ => RefreshSkip()).AddTo(this);
    }

    private void OnDisable()
    {
        _canvasGroup.DOKill();
    }

    public void Show()
    {
        if (_window.activeSelf)
        {
            return;
        }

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

    public void SetScroll(float _progress)
    {
        float _start = -_screen.rect.height * 0.5f;
        float _end = -_lastLine.anchoredPosition.y;
        _content.anchoredPosition = new Vector2(0f, Mathf.Lerp(_start, _end, Mathf.Clamp01(_progress)));
    }

    public void SetSkipCount(int _votes, int _players)
    {
        if (this._votes == _votes && this._players == _players)
        {
            return;
        }

        this._votes = _votes;
        this._players = _players;
        RefreshSkip();
    }

    private void RefreshSkip()
    {
        _skipText.text = _localization != null
            ? _localization.Format(SKIP_FORMAT, _votes, _players)
            : string.Format(SKIP_FORMAT, _votes, _players);
    }
}
