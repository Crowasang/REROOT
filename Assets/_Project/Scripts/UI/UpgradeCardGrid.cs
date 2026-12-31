using System;
using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tab 강화창의 탭·카드·왼쪽 상세 칸. 카드는 빌더가 탭마다 놓는다.
// 카드를 누르면 상세 칸에 보이고, 상세 칸의 구매 버튼이 OnBuyRequested를 보낸다(구매 판단은 프레젠터·호스트).
public class UpgradeCardGrid : MonoBehaviour
{
    public const string BUY_FORMAT = "Buy  {0}";
    // 씨앗 강화도 씨앗만 있으면 언제든 여기서 산다(호스트가 다시 검사).
    public const string SEED_BUY_FORMAT = "Buy  {0} seeds";
    public const string LEVEL_FORMAT = "Lv {0}/{1}";

    [Serializable]
    public struct Tab
    {
        public UpgradeCategory Category;
        public Button Button;
        public Image Background;
        [Tooltip("이 탭의 카드 스크롤 칸(이 탭을 고를 때만 켠다)")]
        public GameObject Content;
        public GameObject Badge;
        public TMP_Text BadgeText;
    }

    [SerializeField] private Tab[] _tabs;
    [SerializeField] private Color _tabColor = new(0.09f, 0.11f, 0.1f, 0.97f);
    [SerializeField] private Color _tabSelectedColor = new(0.3f, 0.26f, 0.14f, 0.97f);

    [Header("왼쪽 상세 칸")]
    [Tooltip("카드를 고르면 켜진다")]
    [SerializeField] private GameObject _detail;
    [SerializeField] private Image _detailIcon;
    [SerializeField] private TMP_Text _detailName;
    [SerializeField] private TMP_Text _detailDescription;
    [SerializeField] private TMP_Text _detailLevel;
    [SerializeField] private Button _buyButton;
    [SerializeField] private TMP_Text _buyText;
    [SerializeField] private float _buyPunchScale = 0.08f;
    [SerializeField] private float _buyPunchDuration = 0.2f;

    private readonly Dictionary<UpgradeData, UpgradeCardView> _cards = new();
    private readonly Dictionary<UpgradeData, UpgradeNodeState> _states = new();
    private readonly Subject<UpgradeData> _onBuyRequested = new();
    private ILocalizationService _localization;
    private UpgradeCardView _selected;
    private int _tabIndex;
    private bool _isBuilt;

    public Observable<UpgradeData> OnBuyRequested => _onBuyRequested;

    private void Awake()
    {
        Build();
    }

    private void OnDestroy()
    {
        _onBuyRequested.Dispose();
        _buyButton.transform.DOKill();
    }

    public void SetLocalization(ILocalizationService _localization)
    {
        this._localization = _localization;
        Build();
        foreach (UpgradeCardView _card in _cards.Values)
        {
            _card.SetLocalization(_localization);
        }

        _localization.Language.Subscribe(_ => RefreshDetail()).AddTo(this);
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford)
    {
        Build();
        if (_upgrade == null || !_cards.TryGetValue(_upgrade, out UpgradeCardView _card))
        {
            return;
        }

        _states[_upgrade] = _state;
        if (!_card.SetState(_state, _level, _nextCost, _canAfford, FindRequirement(_upgrade)))
        {
            return;
        }

        RefreshBadges();
        if (_card == _selected)
        {
            RefreshDetail();
        }
    }

    /// <summary>켜면 모든 탭의 카드를 켜 둔다(미리 그리기). 끄면 고른 탭만 남긴다.</summary>
    public void SetAllTabsShown(bool _isShown)
    {
        Build();
        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].Content.SetActive(_isShown || i == _tabIndex);
        }
    }

    public void PlayPurchased(UpgradeData _upgrade)
    {
        if (_upgrade != null && _cards.TryGetValue(_upgrade, out UpgradeCardView _card) && isActiveAndEnabled)
        {
            _card.PlayPurchased();
            _buyButton.transform.DOKill(true);
            _buyButton.transform.DOPunchScale(Vector3.one * _buyPunchScale, _buyPunchDuration);
        }
    }

    public void PlayRejected(UpgradeData _upgrade)
    {
        if (_upgrade != null && _cards.TryGetValue(_upgrade, out UpgradeCardView _card) && isActiveAndEnabled)
        {
            _card.PlayRejected();
        }
    }

    // 처음 한 번: 카드를 모으고 탭·구매 버튼을 잇는다. 창이 꺼진 채로 시작해도 되도록 Awake와 SetNode 양쪽에서 부른다.
    private void Build()
    {
        if (_isBuilt)
        {
            return;
        }

        _isBuilt = true;
        foreach (UpgradeCardView _card in GetComponentsInChildren<UpgradeCardView>(true))
        {
            if (_card.Data != null && _cards.TryAdd(_card.Data, _card))
            {
                _card.OnClicked.Subscribe(Select).AddTo(this);
            }
        }

        for (int i = 0; i < _tabs.Length; i++)
        {
            int _index = i;
            _tabs[i].Button.OnClickAsObservable().Subscribe(_ => ShowTab(_index)).AddTo(this);
        }

        _buyButton.OnClickAsObservable().Where(_ => _selected != null).Subscribe(_ => _onBuyRequested.OnNext(_selected.Data)).AddTo(this);
        ShowTab(0);
    }

    private void ShowTab(int _index)
    {
        _tabIndex = _index;
        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].Content.SetActive(i == _index);
            _tabs[i].Background.color = i == _index ? _tabSelectedColor : _tabColor;
        }

        // 고른 카드가 다른 탭에 있으면 이 탭의 첫 카드를 고른다.
        if (_selected == null || _selected.Data.Category != _tabs[_index].Category)
        {
            UpgradeCardView _first = _tabs[_index].Content.GetComponentInChildren<UpgradeCardView>(true);
            Select(_first);
        }
    }

    private void Select(UpgradeCardView _card)
    {
        if (_selected != null)
        {
            _selected.SetSelected(false);
        }

        _selected = _card;
        if (_selected != null)
        {
            _selected.SetSelected(true);
        }

        RefreshDetail();
    }

    private void RefreshBadges()
    {
        foreach (Tab _tab in _tabs)
        {
            int _count = UpgradeTabBadge.Count(_states, _tab.Category);
            _tab.Badge.SetActive(_count > 0);
            _tab.BadgeText.text = _count.ToString();
        }
    }

    // 먼저 사야 하는 선행 강화(아직 필요한 레벨에 못 미친 것 중 첫째)
    private UpgradeData FindRequirement(UpgradeData _upgrade)
    {
        foreach (UpgradeData _prerequisite in _upgrade.Prerequisites)
        {
            if (_prerequisite != null && (!_cards.TryGetValue(_prerequisite, out UpgradeCardView _card) || _card.Level < _upgrade.RequiredLevelOf(_prerequisite)))
            {
                return _prerequisite;
            }
        }

        return null;
    }

    private string T(string _english) => _localization != null ? _localization.Text(_english) : _english;

    private string F(string _format, params object[] _args) => _localization != null ? _localization.Format(_format, _args) : string.Format(_format, _args);

    private void RefreshDetail()
    {
        _detail.SetActive(_selected != null);
        if (_selected == null)
        {
            return;
        }

        UpgradeData _data = _selected.Data;
        _detailIcon.sprite = _data.Icon != null ? _data.Icon : _selected.IconSprite;
        _detailIcon.color = _data.Icon != null ? Color.white : _selected.IconColor;
        _detailName.text = T(_data.DisplayName);
        _detailDescription.text = T(_data.Description);
        _detailLevel.text = F(LEVEL_FORMAT, _selected.Level, _data.MaxLevel);

        bool _isSeed = _data.Currency == UpgradeCurrency.Seed;
        _buyButton.interactable = _selected.State == UpgradeNodeState.Affordable;
        _buyText.text = _selected.State == UpgradeNodeState.Maxed ? "MAX"
            : _selected.IsLocked ? UpgradeCardView.RequirementText(_data, _selected.Requirement, _selected.State, _localization)
            : F(_isSeed ? SEED_BUY_FORMAT : BUY_FORMAT, ShortNumber.FormatCost(_selected.NextCost));
    }
}
