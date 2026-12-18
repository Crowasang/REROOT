using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 씨앗 HUD 뷰(메뉴 REROOT/Coop/Build Relic Hud가 만든다). 씨앗 칸은 골드 아이콘 왼쪽에 붙어 골드 글자 폭을 따라간다.
// 가운데 알림·첫 안내는 정해진 시간 뒤 사라지고, 씨앗 아이콘(미리 만든 몇 개)은 화면 가운데에서 씨앗 칸으로 날아간다.
public class RelicHudView : MonoBehaviour, IRelicHudView
{
    public const string FOUND_FORMAT = "Relic found! +{0} seeds";
    public const string FIRST_HINT = "Press Tab: buy permanent upgrades with seeds in the Seeds tab";

    [SerializeField] private GameObject _seedSlot;
    [SerializeField] private TMP_Text _seedText;
    [Tooltip("씨앗이 날아가 닿는 곳(씨앗 칸 아이콘)")]
    [SerializeField] private RectTransform _seedTarget;
    [SerializeField] private TMP_Text _foundText;
    [SerializeField, Min(0.1f)] private float _foundSeconds = 2.5f;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField, Min(0.1f)] private float _hintSeconds = 7f;
    [Tooltip("미리 만들어 둔 날아가는 씨앗 아이콘(꺼 두고 다시 쓴다)")]
    [SerializeField] private RectTransform[] _flyIcons;
    [SerializeField, Min(0.05f)] private float _flySeconds = 0.7f;
    [SerializeField, Min(0f)] private float _flyStagger = 0.08f;
    [SerializeField] private float _flySpread = 90f;
    [SerializeField] private float _fadeSeconds = 0.35f;

    private ILocalizationService _localization;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
    }

    private void Awake()
    {
        _foundText.gameObject.SetActive(false);
        _hintText.gameObject.SetActive(false);
        foreach (RectTransform _icon in _flyIcons)
        {
            _icon.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        _foundText.DOKill();
        _hintText.DOKill();
        _seedTarget.DOKill(true);
        foreach (RectTransform _icon in _flyIcons)
        {
            _icon.DOKill();
        }
    }

    public void SetSeeds(int _seeds, bool _isVisible)
    {
        _seedSlot.SetActive(_isVisible);
        _seedText.text = _seeds.ToString("N0");
    }

    public void ShowFound(int _seeds)
    {
        string _text = _localization != null ? _localization.Format(FOUND_FORMAT, _seeds) : string.Format(FOUND_FORMAT, _seeds);
        ShowFor(_foundText, _text, _foundSeconds);
    }

    public void ShowFirstHint()
    {
        ShowFor(_hintText, _localization != null ? _localization.Text(FIRST_HINT) : FIRST_HINT, _hintSeconds);
    }

    public void PlaySeedFly(int _icons)
    {
        int _count = Mathf.Min(_icons, _flyIcons.Length);
        Vector3 _target = _seedTarget.position;
        Vector3 _start = ((RectTransform)transform).TransformPoint(Vector3.zero);
        for (int i = 0; i < _count; i++)
        {
            RectTransform _icon = _flyIcons[i];
            _icon.DOKill();
            _icon.gameObject.SetActive(true);
            Vector2 _offset = Random.insideUnitCircle * _flySpread;
            _icon.position = _start + new Vector3(_offset.x, _offset.y, 0f);
            _icon.localScale = Vector3.one;
            _icon.DOMove(_target, _flySeconds)
                .SetDelay(i * _flyStagger)
                .SetEase(Ease.InCubic)
                .OnComplete(() =>
                {
                    _icon.gameObject.SetActive(false);
                    // 닿을 때 씨앗 칸이 살짝 튄다.
                    _seedTarget.DOKill(true);
                    _seedTarget.DOPunchScale(Vector3.one * 0.25f, 0.2f, 6);
                });
        }
    }

    private void ShowFor(TMP_Text _label, string _text, float _seconds)
    {
        _label.DOKill();
        _label.text = _text;
        _label.alpha = 1f;
        _label.gameObject.SetActive(true);
        _label.DOFade(0f, _fadeSeconds)
            .SetDelay(_seconds)
            .OnComplete(() => _label.gameObject.SetActive(false));
    }
}
