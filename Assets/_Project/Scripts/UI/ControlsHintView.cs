using DG.Tweening;
using UnityEngine;
using VContainer;

// 화면 아래 가운데 조작키 안내 한 줄(협동 HUD). 게임을 가리지 않게 얇고 반투명하다.
// 잠깐 보였다가 서서히 사라진다. 고정 글자는 LocalizedText로 번역한다.
public class ControlsHintView : MonoBehaviour, IControlsHintView
{
    [SerializeField] private CanvasGroup _group;
    [Tooltip("다 보이는 시간(초). 그 뒤 서서히 사라진다.")]
    [SerializeField, Min(0f)] private float _visibleSeconds = 10f;
    [SerializeField, Min(0f)] private float _fadeSeconds = 1.5f;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void Show()
    {
        _group.DOKill();
        _group.gameObject.SetActive(true);
        _group.alpha = 1f;
        _group.DOFade(0f, _fadeSeconds)
            .SetDelay(_visibleSeconds)
            .OnComplete(() => _group.gameObject.SetActive(false));
    }

    private void OnDestroy()
    {
        if (_group != null)
        {
            _group.DOKill();
        }
    }
}
