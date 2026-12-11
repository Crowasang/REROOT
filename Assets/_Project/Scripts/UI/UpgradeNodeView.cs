using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 스킬트리의 노드 하나. 트리 프리팹 안에 직접 배치하고 강화 데이터를 연결한다.
// 어두운 카드 위에 상태별 색 테두리, 이름, 레벨 점, 목재 비용을 그린다.
public class UpgradeNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // 환생 횟수가 모자란 노드에 비용 대신 보이는 글(필요한 환생 횟수)
    private const string NEEDS_PRESTIGE_FORMAT = "Rebirth {0}";

    [SerializeField] private UpgradeData _data;
    [SerializeField] private Button _button;
    [Tooltip("카드 바탕")]
    [SerializeField] private Image _frame;
    [Tooltip("상태별로 색이 바뀌는 테두리")]
    [SerializeField] private Image _border;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [Tooltip("비용 숫자 또는 MAX")]
    [SerializeField] private TMP_Text _infoText;
    [Tooltip("비용 옆 목재 아이콘. 최대 레벨이면 숨긴다.")]
    [SerializeField] private Image _costIcon;
    [Tooltip("비용 대신 먼저 열 스테이지 이름을 쓸 때의 글자 크기(긴 이름도 카드에 들어가게)")]
    [SerializeField] private float _requirementFontSize = 16f;

    [Header("레벨 점")]
    [Tooltip("레벨 점을 늘어놓을 부모(가로 정렬)")]
    [SerializeField] private RectTransform _pipRoot;
    [SerializeField] private Image _pipPrefab;
    [SerializeField] private Color _pipEmptyColor = new(1f, 1f, 1f, 0.15f);

    [Header("상태별 테두리 색")]
    [SerializeField] private Color _affordableColor = new(0.45f, 0.85f, 0.4f);
    [SerializeField] private Color _tooExpensiveColor = new(0.32f, 0.35f, 0.33f);
    [SerializeField] private Color _ownedColor = new(0.8f, 0.68f, 0.4f);
    [SerializeField] private Color _maxedColor = new(1f, 0.78f, 0.25f);
    [Tooltip("환생 횟수가 모자라 아직 못 사는 노드의 테두리·글자 색(REROOT 버튼 색)")]
    [SerializeField] private Color _needsPrestigeColor = new(0.35f, 0.8f, 0.72f);

    [Header("카드·글자 색")]
    [SerializeField] private Color _cardColor = new(0.09f, 0.11f, 0.1f, 0.96f);
    [Tooltip("최대 레벨 카드 바탕. 금빛이 살짝 돈다.")]
    [SerializeField] private Color _maxedCardColor = new(0.17f, 0.13f, 0.06f, 0.96f);
    [SerializeField] private Color _nameColor = new(0.93f, 0.92f, 0.86f);
    [Tooltip("아직 살 수 없는 노드의 이름 색")]
    [SerializeField] private Color _dimNameColor = new(0.6f, 0.62f, 0.6f);
    [SerializeField] private Color _costColor = new(0.95f, 0.93f, 0.85f);
    [SerializeField] private Color _notEnoughCostColor = new(0.95f, 0.45f, 0.4f);
    [Tooltip("최대 레벨 노드의 MAX 글자 색")]
    [SerializeField] private Color _maxedTextColor = new(1f, 0.8f, 0.3f);

    [Header("연출")]
    [SerializeField] private float _punchScale = 0.15f;
    [SerializeField] private float _punchDuration = 0.25f;
    [SerializeField] private float _shakeStrength = 8f;
    [SerializeField] private float _shakeDuration = 0.3f;
    [SerializeField] private float _hoverScale = 1.06f;
    [SerializeField] private float _hoverDuration = 0.12f;

    private readonly Subject<UpgradeData> _onClicked = new();
    private readonly Subject<UpgradeNodeView> _onHoverStarted = new();
    private readonly Subject<UpgradeNodeView> _onHoverEnded = new();
    private readonly List<Image> _pips = new();
    private RectTransform _rect;
    private Vector2 _restPosition;
    private ILocalizationService _localization;
    private float _infoFontSize = -1f;

    public UpgradeData Data => _data;
    public RectTransform Rect => _rect != null ? _rect : _rect = (RectTransform)transform;
    public UpgradeNodeState State { get; private set; } = UpgradeNodeState.Hidden;
    public int Level { get; private set; }
    public long NextCost { get; private set; } = -1;
    // NeedsPreviousStage일 때 먼저 열어야 하는 스테이지 이름(영어)
    public string RequiredStage { get; private set; }
    public Observable<UpgradeData> OnClicked => _onClicked;
    public Observable<UpgradeNodeView> OnHoverStarted => _onHoverStarted;
    public Observable<UpgradeNodeView> OnHoverEnded => _onHoverEnded;

    /// <summary>화면(트리 패널)이 언어 서비스를 넘겨 준다. 언어가 바뀌면 강화 이름을 다시 그린다.</summary>
    public void SetLocalization(ILocalizationService _localization)
    {
        this._localization = _localization;
        _localization.Language.Subscribe(_ =>
        {
            if (_data != null)
            {
                _nameText.text = _localization.Text(_data.DisplayName);
            }
        }).AddTo(this);
    }

    private void Awake()
    {
        _restPosition = Rect.anchoredPosition;
        _button.OnClickAsObservable().Subscribe(_ => _onClicked.OnNext(_data)).AddTo(this);

        if (_data != null)
        {
            _nameText.text = _localization != null ? _localization.Text(_data.DisplayName) : _data.DisplayName;
            if (_icon != null)
            {
                // 아이콘이 아직 없는 강화는 이름과 비용만 보여준다.
                _icon.sprite = _data.Icon;
                _icon.enabled = _data.Icon != null;
            }

            BuildPips();
        }
    }

    private void OnDisable()
    {
        // 연출 중에 꺼져도 크기·위치가 어긋난 채로 남지 않게 되돌린다.
        transform.DOKill(true);
        Rect.DOKill(true);
        transform.localScale = Vector3.one;
        Rect.anchoredPosition = _restPosition;
    }

    private void OnDestroy()
    {
        _onClicked.Dispose();
        _onHoverStarted.Dispose();
        _onHoverEnded.Dispose();
    }

    public void OnPointerEnter(PointerEventData _eventData)
    {
        transform.DOKill(true);
        transform.DOScale(_hoverScale, _hoverDuration);
        _onHoverStarted.OnNext(this);
    }

    public void OnPointerExit(PointerEventData _eventData)
    {
        transform.DOKill(true);
        transform.DOScale(1f, _hoverDuration);
        _onHoverEnded.OnNext(this);
    }

    /// <summary>상태를 그린다. canAfford: 다음 비용을 지금 낼 수 있는지(비용 글자 색). requiredStage: 먼저 열어야 하는 스테이지 이름(영어).</summary>
    public void SetState(UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford, string _requiredStage = null)
    {
        State = _state;
        Level = _level;
        NextCost = _nextCost;
        RequiredStage = _requiredStage;

        bool _visible = _state != UpgradeNodeState.Hidden;
        if (gameObject.activeSelf != _visible)
        {
            gameObject.SetActive(_visible);
        }

        if (!_visible)
        {
            return;
        }

        Color _stateColor = _state switch
        {
            UpgradeNodeState.Affordable => _affordableColor,
            UpgradeNodeState.Owned => _ownedColor,
            UpgradeNodeState.Maxed => _maxedColor,
            UpgradeNodeState.NeedsPrestige => _needsPrestigeColor,
            _ => _tooExpensiveColor,
        };
        _border.color = _stateColor;
        _frame.color = _state == UpgradeNodeState.Maxed ? _maxedCardColor : _cardColor;
        bool _isDim = _level == 0 && (_state == UpgradeNodeState.TooExpensive || _state == UpgradeNodeState.NeedsPrestige || _state == UpgradeNodeState.NeedsPreviousStage);
        _nameText.color = _isDim ? _dimNameColor : _nameColor;
        RefreshPips(_level, _stateColor);

        // 원래 글자 크기를 기억해 두고, 스테이지 이름을 쓸 때만 줄인다.
        if (_infoFontSize < 0f)
        {
            _infoFontSize = _infoText.fontSize;
        }

        _infoText.fontSize = _state == UpgradeNodeState.NeedsPreviousStage ? _requirementFontSize : _infoFontSize;

        // 비용 대신 먼저 열어야 하는 스테이지를 보여준다.
        if (_state == UpgradeNodeState.NeedsPreviousStage)
        {
            _infoText.text = _localization != null ? _localization.Text(_requiredStage) : _requiredStage;
            _infoText.color = _dimNameColor;
            _costIcon.gameObject.SetActive(false);
            return;
        }

        // 비용 대신 필요한 환생 횟수를 보여준다.
        if (_state == UpgradeNodeState.NeedsPrestige)
        {
            _infoText.text = _localization != null ? _localization.Format(NEEDS_PRESTIGE_FORMAT, _data.RequiredPrestiges) : string.Format(NEEDS_PRESTIGE_FORMAT, _data.RequiredPrestiges);
            _infoText.color = _needsPrestigeColor;
            _costIcon.gameObject.SetActive(false);
            return;
        }

        if (_state == UpgradeNodeState.Maxed)
        {
            _infoText.text = "MAX";
            _infoText.color = _maxedTextColor;
            // 이미지만 끄면 가로 정렬이 아이콘 자리를 남겨 MAX가 한쪽으로 밀린다.
            _costIcon.gameObject.SetActive(false);
            return;
        }

        _infoText.text = ShortNumber.Format(_nextCost);
        _infoText.color = _canAfford ? _costColor : _notEnoughCostColor;
        _costIcon.gameObject.SetActive(true);
    }

    public void PlayPurchased()
    {
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * _punchScale, _punchDuration);
    }

    public void PlayRejected()
    {
        Rect.DOKill(true);
        Rect.anchoredPosition = _restPosition;
        Rect.DOShakeAnchorPos(_shakeDuration, _shakeStrength).OnComplete(() => Rect.anchoredPosition = _restPosition);
    }

    // 최대 레벨만큼 점을 만든다. 1레벨짜리(해금 등)는 점 없이 둔다.
    private void BuildPips()
    {
        if (_pipRoot == null || _pipPrefab == null)
        {
            return;
        }

        // 원본 점은 복제용이라 항상 숨긴다(1레벨짜리 노드에서 점 하나가 남지 않게).
        _pipPrefab.gameObject.SetActive(false);
        if (_data.MaxLevel <= 1)
        {
            return;
        }

        for (int _i = 0; _i < _data.MaxLevel; _i++)
        {
            Image _pip = Instantiate(_pipPrefab, _pipRoot);
            _pip.gameObject.SetActive(true);
            _pips.Add(_pip);
        }
    }

    private void RefreshPips(int _level, Color _filledColor)
    {
        for (int _i = 0; _i < _pips.Count; _i++)
        {
            _pips[_i].color = _i < _level ? _filledColor : _pipEmptyColor;
        }
    }
}
