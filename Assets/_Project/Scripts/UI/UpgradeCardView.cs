using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tab 강화창 카드 하나(강화 단계 하나). 빌더가 탭마다 놓고 강화 데이터를 연결한다.
// 누르면 왼쪽 상세 칸에 보이고, 사는 건 상세 칸의 구매 버튼으로 한다(UpgradeCardGrid).
public class UpgradeCardView : MonoBehaviour
{
    public const string REQUIRES_FORMAT = "Requires {0}";
    // 목재 강화가 씨앗 강화를 먼저 사야 열릴 때(씨앗 탭에서 찾게)
    public const string REQUIRES_SEED_FORMAT = "Requires {0} (seed)";
    public const string REQUIRES_MAXED_FORMAT = "Max out {0}";
    public const string LOCKED_TEXT = "Locked";
    public const string NEEDS_RELICS_FORMAT = "Needs {0} relics";

    [SerializeField] private UpgradeData _data;
    [SerializeField] private Button _button;
    [Tooltip("상태별로 색이 바뀌는 테두리")]
    [SerializeField] private Image _border;
    [Tooltip("강화 아이콘. 데이터에 아이콘이 없으면 빌더가 칠한 탭 색 동그라미가 그대로 보인다.")]
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _effectText;
    [Tooltip("비용 또는 MAX")]
    [SerializeField] private TMP_Text _costText;
    [Tooltip("선행 강화를 안 사서 잠겼을 때 아이콘·바탕을 어둡게 덮는 것(글자 뒤에 있다)")]
    [SerializeField] private GameObject _lock;

    [Header("색")]
    [SerializeField] private Color _affordableColor = new(0.45f, 0.85f, 0.4f);
    [SerializeField] private Color _idleColor = new(0.32f, 0.35f, 0.33f);
    [SerializeField] private Color _maxedColor = new(1f, 0.78f, 0.25f);
    [SerializeField] private Color _selectedColor = new(0.95f, 0.93f, 0.85f);
    [SerializeField] private Color _nameColor = new(0.93f, 0.92f, 0.86f);
    [SerializeField] private Color _lockedTextColor = new(0.6f, 0.62f, 0.6f);
    [SerializeField] private Color _effectColor = new(0.6f, 0.62f, 0.6f);
    [SerializeField] private Color _requirementColor = new(0.95f, 0.6f, 0.45f);
    [SerializeField] private Color _costColor = new(0.95f, 0.93f, 0.85f);
    [SerializeField] private Color _notEnoughCostColor = new(0.95f, 0.45f, 0.4f);

    [Header("연출")]
    [SerializeField] private float _punchScale = 0.08f;
    [SerializeField] private float _punchDuration = 0.25f;
    [SerializeField] private float _shakeStrength = 8f;
    [SerializeField] private float _shakeDuration = 0.3f;

    private readonly Subject<UpgradeCardView> _onClicked = new();
    private ILocalizationService _localization;
    private UpgradeData _requirement;
    private bool _canAfford;
    private bool _hasState;
    private bool _isSelected;

    public UpgradeData Data => _data;
    public UpgradeNodeState State { get; private set; } = UpgradeNodeState.Hidden;
    public int Level { get; private set; }
    public long NextCost { get; private set; } = -1;
    // 잠겼을 때 먼저 사야 하는 강화(없으면 null)
    public UpgradeData Requirement => _requirement;
    // 상세 칸이 같은 그림(데이터 아이콘이 없으면 탭 색 동그라미)을 크게 그릴 때 쓴다.
    public Sprite IconSprite => _icon.sprite;
    public Color IconColor => _icon.color;
    public bool IsLocked => State is UpgradeNodeState.Hidden or UpgradeNodeState.NeedsRelics or UpgradeNodeState.NeedsPreviousStage;
    public Observable<UpgradeCardView> OnClicked => _onClicked;

    private void Awake()
    {
        _button.OnClickAsObservable().Subscribe(_ => _onClicked.OnNext(this)).AddTo(this);
        if (_data != null && _data.Icon != null)
        {
            _icon.sprite = _data.Icon;
            _icon.color = Color.white;
        }
    }

    private void OnDestroy()
    {
        _onClicked.Dispose();
        transform.DOKill();
    }

    public void SetLocalization(ILocalizationService _localization)
    {
        this._localization = _localization;
        _localization.Language.Subscribe(_ => Redraw()).AddTo(this);
    }

    /// <summary>카드 상태를 바꾼다. 앞과 똑같으면 다시 그리지 않고 false(분쇄기가 가는 동안 골드가 계속 바뀌어도 대부분의 카드는 그대로다).</summary>
    public bool SetState(UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford, UpgradeData _requirement)
    {
        if (_hasState && State == _state && Level == _level && NextCost == _nextCost && this._canAfford == _canAfford
            && ReferenceEquals(this._requirement, _requirement))
        {
            return false;
        }

        _hasState = true;
        State = _state;
        Level = _level;
        NextCost = _nextCost;
        this._canAfford = _canAfford;
        this._requirement = _requirement;
        Redraw();
        return true;
    }

    public void SetSelected(bool _isSelected)
    {
        this._isSelected = _isSelected;
        Redraw();
    }

    public void PlayPurchased()
    {
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * _punchScale, _punchDuration);
    }

    public void PlayRejected()
    {
        transform.DOKill(true);
        transform.DOShakePosition(_shakeDuration, new Vector3(_shakeStrength, 0f, 0f));
    }

    private string T(string _english) => _localization != null ? _localization.Text(_english) : _english;

    /// <summary>잠긴 카드·상세 칸 글자: 유물이 모자라면 "Needs N relics", 아니면 "Requires ○○"(먼저 살 강화를 모르면 "Locked").</summary>
    public static string RequirementText(UpgradeData _upgrade, UpgradeData _requirement, UpgradeNodeState _state, ILocalizationService _localization)
    {
        if (_state == UpgradeNodeState.NeedsRelics)
        {
            return _localization != null
                ? _localization.Format(NEEDS_RELICS_FORMAT, _upgrade.RequiredRelics)
                : string.Format(NEEDS_RELICS_FORMAT, _upgrade.RequiredRelics);
        }

        if (_requirement == null)
        {
            return _localization != null ? _localization.Text(LOCKED_TEXT) : LOCKED_TEXT;
        }

        string _format = _upgrade.RequiresMaxedPrerequisites ? REQUIRES_MAXED_FORMAT
            : _requirement.Currency != _upgrade.Currency ? REQUIRES_SEED_FORMAT : REQUIRES_FORMAT;
        string _name = _localization != null ? _localization.Text(_requirement.DisplayName) : _requirement.DisplayName;
        return _localization != null ? _localization.Format(_format, _name) : string.Format(_format, _name);
    }

    private void Redraw()
    {
        if (_data == null)
        {
            return;
        }

        _nameText.text = T(_data.DisplayName);
        _nameText.color = IsLocked ? _lockedTextColor : _nameColor;
        _levelText.text = $"{Level}/{_data.MaxLevel}";

        // 잠겼으면 효과 줄 자리에 먼저 살 강화를 쓰고 비용은 숨긴다.
        _lock.SetActive(IsLocked);
        _effectText.text = IsLocked ? RequirementText(_data, _requirement, State, _localization) : T(_data.Description);
        _effectText.color = IsLocked ? _requirementColor : _effectColor;
        _costText.gameObject.SetActive(!IsLocked);

        bool _isMaxed = State == UpgradeNodeState.Maxed;
        _costText.text = _isMaxed ? "MAX" : ShortNumber.FormatCost(NextCost);
        _costText.color = _isMaxed ? _maxedColor : _canAfford ? _costColor : _notEnoughCostColor;

        _border.color = _isSelected ? _selectedColor
            : _isMaxed ? _maxedColor
            : State == UpgradeNodeState.Affordable ? _affordableColor
            : _idleColor;
    }
}
