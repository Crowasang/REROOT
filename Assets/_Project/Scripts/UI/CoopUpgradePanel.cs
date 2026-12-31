using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

// 협동 강화창 뷰(Tab). 강화 탭·카드(UpgradeCardGrid), 팀 돈·씨앗, 벤 나무 %를 그린다.
// 이 오브젝트는 늘 켜 두고(Tab을 받아야 하므로) 창(_window)만 켜고 끈다. 구매 판단은 CoopUpgradePresenter가 한다.
public class CoopUpgradePanel : MonoBehaviour, ICoopUpgradeView
{
    public const string FOREST_FORMAT = "Felled {0}%  ({1} / {2})";
    public const string CLOSE_FORMAT = "{0} to close";
    public const string TEAM_SEEDS_FORMAT = "Seeds {0}";

    [Header("창")]
    [Tooltip("열고 닫는 창. 이 오브젝트(입력을 받음)의 자식이다.")]
    [SerializeField] private GameObject _window;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 0.15f;
    [SerializeField] private TMP_Text _moneyText;
    [Tooltip("돈 밑에 보이는 팀 씨앗")]
    [SerializeField] private TMP_Text _teamSeedsText;
    [Tooltip("돈이 줄면(샀으면) 돈 숫자가 이만큼 튄다")]
    [SerializeField] private float _moneyPunchScale = 0.15f;
    [SerializeField] private float _moneyPunchDuration = 0.25f;
    [SerializeField] private Button _closeButton;
    [SerializeField] private UpgradeCardGrid _cards;
    [Tooltip("숲 전체 중 벤 나무 %")]
    [SerializeField] private TMP_Text _forestProgressText;

    [Tooltip("닫는 키 안내")]
    [SerializeField] private TMP_Text _hintText;

    [Header("입력")]
    [SerializeField] private InputAction _toggleAction = new("ToggleUpgrades", InputActionType.Button, "<Keyboard>/tab");
    [SerializeField] private InputAction _cancelAction = new("CloseUpgrades", InputActionType.Button, "<Keyboard>/escape");

    private readonly Subject<Unit> _onToggleRequested = new();
    private readonly Subject<Unit> _onCancelRequested = new();
    private ILocalizationService _localization;
    private int _teamSeeds;
    private long _shownMoney = -1;
    private long _felled;
    private long _treeTotal;

    public Observable<Unit> OnToggleRequested => _onToggleRequested;
    public Observable<Unit> OnCloseRequested => _closeButton.OnClickAsObservable();
    public Observable<Unit> OnCancelRequested => _onCancelRequested;
    public Observable<UpgradeData> OnNodeClicked => _cards.OnBuyRequested;

    [Inject]
    public void Construct(ILocalizationService _localization, IKeyBindings _keys)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _cards.SetLocalization(_localization);
        _localization.Language.Subscribe(_ =>
        {
            RefreshTeamSeedsText();
            RefreshForestText();
        }).AddTo(this);
        _keys.Version.Subscribe(_ => _toggleAction.ApplyBindingOverride(0, _keys.PathOf(KeyAction.Upgrades))).AddTo(this);
        _keys.Version.CombineLatest(_localization.Language, (_, _) => KeyLabel.Of(_keys, KeyAction.Upgrades))
            .Subscribe(_key => _hintText.text = _localization.Format(CLOSE_FORMAT, _key)).AddTo(this);
    }

    private void OnEnable()
    {
        _toggleAction.performed += HandleToggle;
        _cancelAction.performed += HandleCancel;
        _toggleAction.Enable();
        _cancelAction.Enable();
    }

    private void OnDisable()
    {
        _toggleAction.performed -= HandleToggle;
        _cancelAction.performed -= HandleCancel;
        _toggleAction.Disable();
        _cancelAction.Disable();
        _canvasGroup.DOKill();
        _moneyText.transform.DOKill(true);
    }

    private void OnDestroy()
    {
        _onToggleRequested.Dispose();
        _onCancelRequested.Dispose();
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

    public void SetAllTabsShown(bool _isShown)
    {
        _cards.SetAllTabsShown(_isShown);
    }

    public void SetMoney(long _money)
    {
        // 창이 열려 있을 때 돈이 줄면(샀으면) 숫자를 튀겨 쓴 게 보이게 한다. 갈아서 느는 건 조용히.
        if (_money < _shownMoney && _window.activeInHierarchy)
        {
            _moneyText.transform.DOKill(true);
            _moneyText.transform.DOPunchScale(Vector3.one * _moneyPunchScale, _moneyPunchDuration);
        }

        _shownMoney = _money;
        _moneyText.text = ShortNumber.Format(_money);
    }

    public void SetSeeds(int _seeds)
    {
        _teamSeeds = _seeds;
        RefreshTeamSeedsText();
    }

    private void RefreshTeamSeedsText()
    {
        if (_teamSeedsText == null)
        {
            return;
        }

        string _seeds = ShortNumber.Format(_teamSeeds);
        _teamSeedsText.text = _localization != null ? _localization.Format(TEAM_SEEDS_FORMAT, _seeds) : string.Format(TEAM_SEEDS_FORMAT, _seeds);
    }

    public void SetForestProgress(long _felled, long _total)
    {
        this._felled = _felled;
        _treeTotal = _total;
        RefreshForestText();
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford)
    {
        _cards.SetNode(_upgrade, _state, _level, _nextCost, _canAfford);
    }

    public void PlayPurchased(UpgradeData _upgrade)
    {
        _cards.PlayPurchased(_upgrade);
    }

    public void PlayRejected(UpgradeData _upgrade)
    {
        _cards.PlayRejected(_upgrade);
    }

    private void RefreshForestText()
    {
        string _percent = ForestProgress.PercentText(_felled, _treeTotal);
        string _felledText = _felled.ToString("N0");
        string _totalText = _treeTotal.ToString("N0");
        _forestProgressText.text = _localization != null
            ? _localization.Format(FOREST_FORMAT, _percent, _felledText, _totalText)
            : string.Format(FOREST_FORMAT, _percent, _felledText, _totalText);
    }

    private void HandleToggle(InputAction.CallbackContext _context)
    {
        _onToggleRequested.OnNext(Unit.Default);
    }

    private void HandleCancel(InputAction.CallbackContext _context)
    {
        if (!_window.activeSelf)
        {
            return;
        }

        _onCancelRequested.OnNext(Unit.Default);
    }
}
