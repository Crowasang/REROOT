using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 표시만 맡는 뷰. 어떤 시스템에서 값이 오는지는 모르고, UIManager가 값을 넣어 준다.
public class SessionHud : MonoBehaviour, IHudView
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 0.2f;
    [SerializeField] private Image _timeFill;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _woodText;
    [SerializeField] private Button _pauseButton;

    [Header("남은 시간 색")]
    [Tooltip("시간이 넉넉할 때 바 색")]
    [SerializeField] private Color _timeColor = new(0.45f, 0.8f, 0.4f);
    [Tooltip("이 비율 밑으로 남으면 바가 경고 색으로 바뀐다")]
    [SerializeField, Range(0f, 1f)] private float _warningRatio = 0.25f;
    [SerializeField] private Color _warningColor = new(0.9f, 0.3f, 0.25f);

    public Observable<Unit> OnPauseClicked => _pauseButton.OnClickAsObservable();

    private void OnDestroy()
    {
        _canvasGroup.DOKill();
    }

    public void Show()
    {
        _canvasGroup.DOKill();
        _canvasGroup.blocksRaycasts = true;
        _canvasGroup.DOFade(1f, _fadeDuration);
    }

    public void Hide()
    {
        _canvasGroup.DOKill();
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.DOFade(0f, _fadeDuration);
    }

    public void SetTime(float _ratio, int _seconds)
    {
        float _clamped = Mathf.Clamp01(_ratio);
        // 채우기(Filled) 대신 바 오른쪽 끝을 당긴다. 둥근 바의 양 끝 모양이 줄어들어도 찌그러지지 않는다.
        RectTransform _fillRect = _timeFill.rectTransform;
        _fillRect.anchorMax = new Vector2(_clamped, _fillRect.anchorMax.y);
        _timeFill.enabled = _clamped > 0f;
        _timeFill.color = _clamped <= _warningRatio ? _warningColor : _timeColor;
        _timeText.text = $"{_seconds}s";
    }

    public void SetWood(int _wood)
    {
        _woodText.text = $"{_wood:N0}";
    }
}
