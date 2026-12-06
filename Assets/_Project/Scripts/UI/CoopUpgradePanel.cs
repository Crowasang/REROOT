using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

// 협동 강화창 뷰(Tab). 자식으로 놓인 노드(UpgradeNodeView)를 모아 선행 관계대로 연결선을 긋고, 툴팁과 팀 돈을 그린다.
// 노드 자리는 프리팹에 놓여 있다(갈래마다 밑에서 위로 한 칸씩. 처음 배치는 REROOT/Coop/Build Upgrade Panel 도구가 한다).
// 이 오브젝트는 늘 켜 두고(Tab을 받아야 하므로) 창(_window)만 켜고 끈다. 구매 판단은 CoopUpgradePresenter가 한다.
public class CoopUpgradePanel : MonoBehaviour, ICoopUpgradeView
{
    [Header("창")]
    [Tooltip("열고 닫는 창. 이 오브젝트(입력을 받음)의 자식이다.")]
    [SerializeField] private GameObject _window;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 0.15f;
    [SerializeField] private TMP_Text _moneyText;
    [SerializeField] private Button _closeButton;

    [Header("트리")]
    [Tooltip("노드들의 부모")]
    [SerializeField] private RectTransform _content;
    [Tooltip("연결선의 부모(노드보다 뒤에 그려지도록 _content의 첫 자식)")]
    [SerializeField] private RectTransform _lineRoot;
    [SerializeField] private Image _linePrefab;
    [SerializeField] private float _lineThickness = 6f;
    [SerializeField] private Color _lineColor = new(1f, 1f, 1f, 0.15f);
    [Tooltip("아래 칸을 사서 길이 열린 연결선 색")]
    [SerializeField] private Color _lineOpenColor = new(0.95f, 0.78f, 0.4f, 0.85f);

    [Header("툴팁")]
    [SerializeField] private RectTransform _tooltip;
    [SerializeField] private TMP_Text _tooltipTitle;
    [SerializeField] private TMP_Text _tooltipBody;
    [SerializeField] private Vector2 _tooltipOffset = new(0f, 90f);

    [Header("입력")]
    [SerializeField] private InputAction _toggleAction = new("ToggleUpgrades", InputActionType.Button, "<Keyboard>/tab");
    [SerializeField] private InputAction _cancelAction = new("CloseUpgrades", InputActionType.Button, "<Keyboard>/escape");

    private readonly Dictionary<UpgradeData, UpgradeNodeView> _nodes = new();
    private readonly List<(Image line, UpgradeNodeView from, UpgradeNodeView to)> _lines = new();
    private readonly Subject<UpgradeData> _onNodeClicked = new();
    private readonly Subject<Unit> _onToggleRequested = new();
    private readonly Subject<Unit> _onCancelRequested = new();
    private UpgradeNodeView _hoveredNode;
    private ILocalizationService _localization;
    private int _money;
    private bool _isBuilt;

    public Observable<Unit> OnToggleRequested => _onToggleRequested;
    public Observable<Unit> OnCloseRequested => _closeButton.OnClickAsObservable();
    public Observable<Unit> OnCancelRequested => _onCancelRequested;
    public Observable<UpgradeData> OnNodeClicked => _onNodeClicked;

    private void Awake()
    {
        Build();
        _linePrefab.gameObject.SetActive(false);
        HideTooltip();
    }

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        foreach (UpgradeNodeView _node in GetComponentsInChildren<UpgradeNodeView>(true))
        {
            _node.SetLocalization(_localization);
        }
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
    }

    private void OnDestroy()
    {
        _onNodeClicked.Dispose();
        _onToggleRequested.Dispose();
        _onCancelRequested.Dispose();
    }

    public void Show()
    {
        _window.SetActive(true);
        HideTooltip();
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

        HideTooltip();
        _canvasGroup.DOKill();
        _window.SetActive(false);
    }

    public void SetMoney(int _money)
    {
        this._money = _money;
        _moneyText.text = ShortNumber.Format(_money);
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost)
    {
        Build();
        if (_upgrade == null || !_nodes.TryGetValue(_upgrade, out UpgradeNodeView _node))
        {
            return;
        }

        _node.SetState(_state, _level, _nextCost, _nextCost >= 0 && _nextCost <= _money);
        RefreshLines(_node);

        if (_hoveredNode == _node)
        {
            ShowTooltip(_node);
        }
    }

    public void PlayPurchased(UpgradeData _upgrade)
    {
        if (_upgrade != null && _nodes.TryGetValue(_upgrade, out UpgradeNodeView _node) && _window.activeSelf)
        {
            _node.PlayPurchased();
        }
    }

    public void PlayRejected(UpgradeData _upgrade)
    {
        if (_upgrade != null && _nodes.TryGetValue(_upgrade, out UpgradeNodeView _node) && _window.activeSelf)
        {
            _node.PlayRejected();
        }
    }

    private void HandleToggle(InputAction.CallbackContext _context)
    {
        _onToggleRequested.OnNext(Unit.Default);
    }

    private void HandleCancel(InputAction.CallbackContext _context)
    {
        if (_window.activeSelf)
        {
            _onCancelRequested.OnNext(Unit.Default);
        }
    }

    // 처음 한 번: 자식 노드를 모으고 선행 관계마다 연결선을 만든다.
    // 창이 꺼진 채로 시작해도 첫 SetNode에서 만들어지도록 Awake와 SetNode 양쪽에서 부른다.
    private void Build()
    {
        if (_isBuilt)
        {
            return;
        }

        _isBuilt = true;
        foreach (UpgradeNodeView _node in _content.GetComponentsInChildren<UpgradeNodeView>(true))
        {
            if (_node.Data == null || !_nodes.TryAdd(_node.Data, _node))
            {
                continue;
            }

            _node.OnClicked.Subscribe(_onNodeClicked.OnNext).AddTo(this);
            _node.OnHoverStarted.Subscribe(ShowTooltip).AddTo(this);
            _node.OnHoverEnded.Where(_ended => _ended == _hoveredNode).Subscribe(_ => HideTooltip()).AddTo(this);
        }

        foreach (UpgradeNodeView _node in _nodes.Values)
        {
            foreach (UpgradeData _prerequisite in _node.Data.Prerequisites)
            {
                if (_prerequisite != null && _nodes.TryGetValue(_prerequisite, out UpgradeNodeView _from))
                {
                    _lines.Add((CreateLine(_from, _node), _from, _node));
                }
            }
        }
    }

    private Image CreateLine(UpgradeNodeView _from, UpgradeNodeView _to)
    {
        Vector2 _start = _lineRoot.InverseTransformPoint(_from.Rect.position);
        Vector2 _end = _lineRoot.InverseTransformPoint(_to.Rect.position);
        Vector2 _delta = _end - _start;

        Image _line = Instantiate(_linePrefab, _lineRoot);
        _line.color = _lineColor;
        _line.raycastTarget = false;
        RectTransform _rect = _line.rectTransform;
        _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 0.5f);
        _rect.sizeDelta = new Vector2(_delta.magnitude, _lineThickness);
        _rect.localPosition = (_start + _end) * 0.5f;
        _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_delta.y, _delta.x) * Mathf.Rad2Deg);
        _line.gameObject.SetActive(false);
        return _line;
    }

    // 양 끝 노드가 모두 보일 때만 선을 보인다. 아래 칸을 샀으면(길이 열렸으면) 밝은 색으로 칠한다.
    private void RefreshLines(UpgradeNodeView _changed)
    {
        foreach ((Image _line, UpgradeNodeView _from, UpgradeNodeView _to) in _lines)
        {
            if (_from != _changed && _to != _changed)
            {
                continue;
            }

            _line.gameObject.SetActive(_from.State != UpgradeNodeState.Hidden && _to.State != UpgradeNodeState.Hidden);
            bool _isOpen = _from.State == UpgradeNodeState.Owned || _from.State == UpgradeNodeState.Maxed;
            _line.color = _isOpen ? _lineOpenColor : _lineColor;
        }
    }

    private string T(string _english) => _localization != null ? _localization.Text(_english) : _english;

    private string F(string _englishFormat, params object[] _args) => _localization != null ? _localization.Format(_englishFormat, _args) : string.Format(_englishFormat, _args);

    private void ShowTooltip(UpgradeNodeView _node)
    {
        _hoveredNode = _node;
        UpgradeData _data = _node.Data;
        _tooltipTitle.text = T(_data.DisplayName);

        string _progress = _node.State == UpgradeNodeState.Maxed
            ? "MAX"
            : F("Lv {0}/{1}   Cost {2}", _node.Level, _data.MaxLevel, _node.NextCost.ToString("N0"));
        _tooltipBody.text = string.IsNullOrEmpty(_data.Description) ? _progress : $"{T(_data.Description)}\n{_progress}";

        _tooltip.position = _node.Rect.position + (Vector3)(_tooltipOffset * _content.lossyScale.x);
        _tooltip.gameObject.SetActive(true);
    }

    private void HideTooltip()
    {
        _hoveredNode = null;
        if (_tooltip != null)
        {
            _tooltip.gameObject.SetActive(false);
        }
    }
}
