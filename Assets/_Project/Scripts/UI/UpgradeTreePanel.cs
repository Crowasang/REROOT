using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

// 강화 스킬트리 화면 뷰. 자식으로 배치된 노드를 모아 선행 관계대로 연결선을 긋고,
// 드래그(ScrollRect)와 휠 확대·축소, 툴팁, 엔딩 확인 창을 맡는다. 구매 판단은 UpgradeState가 한다.
public class UpgradeTreePanel : MonoBehaviour, IUpgradeTreeView
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 0.2f;

    [Header("트리")]
    [Tooltip("ScrollRect의 Content. 확대·축소는 이 크기를 바꾼다.")]
    [SerializeField] private RectTransform _content;
    [Tooltip("노드 아래에 깔리는 연결선 부모")]
    [SerializeField] private RectTransform _lineRoot;
    [SerializeField] private Image _linePrefab;
    [SerializeField] private float _lineThickness = 6f;
    [Tooltip("아직 선행 강화를 사지 않은 연결선")]
    [SerializeField] private Color _lineColor = new(1f, 1f, 1f, 0.15f);
    [Tooltip("선행 강화를 사서 길이 열린 연결선")]
    [SerializeField] private Color _lineOpenColor = new(0.95f, 0.78f, 0.4f, 0.85f);

    [Header("확대·축소")]
    [SerializeField] private InputAction _zoomAction = new("Zoom", InputActionType.PassThrough, "<Mouse>/scroll/y");
    [SerializeField] private float _zoomStep = 0.1f;
    [SerializeField] private float _minZoom = 0.5f;
    [SerializeField] private float _maxZoom = 1.5f;

    [Header("위쪽·아래쪽")]
    [SerializeField] private TMP_Text _woodText;
    [SerializeField] private Button _startButton;

    [Header("스테이지 선택")]
    [SerializeField] private TMP_Text _stageText;
    [SerializeField] private Button _previousStageButton;
    [SerializeField] private Button _nextStageButton;
    [Tooltip("스테이지 이름 위의 투명 버튼. 누르면 스테이지 목록 창을 연다.")]
    [SerializeField] private Button _stageNameButton;

    [Header("스테이지 목록 창")]
    [SerializeField] private GameObject _stageList;
    [Tooltip("창 바깥(어두운 배경)을 누르면 닫는다.")]
    [SerializeField] private Button _stageListCloseButton;
    [SerializeField] private RectTransform _stageRowRoot;
    [Tooltip("복제용 줄(꺼 둔다)")]
    [SerializeField] private StageListRow _stageRowPrefab;

    [Header("툴팁")]
    [SerializeField] private RectTransform _tooltip;
    [SerializeField] private TMP_Text _tooltipTitle;
    [SerializeField] private TMP_Text _tooltipBody;
    [SerializeField] private Vector2 _tooltipOffset = new(0f, 90f);

    [Header("엔딩 확인 창")]
    [SerializeField] private GameObject _endingConfirm;
    [SerializeField] private Button _confirmYesButton;
    [SerializeField] private Button _confirmNoButton;

    [Header("REROOT(환생)")]
    [SerializeField] private Button _prestigeButton;
    [Tooltip("버튼 안 진행 바. 오른쪽 끝(anchorMax.x)을 진행률만큼 당긴다.")]
    [SerializeField] private RectTransform _prestigeFill;
    [SerializeField] private TMP_Text _prestigeText;
    [SerializeField] private GameObject _prestigeConfirm;
    [SerializeField] private Button _prestigeYesButton;
    [SerializeField] private Button _prestigeNoButton;

    private readonly Dictionary<UpgradeData, UpgradeNodeView> _nodes = new();
    private readonly List<(Image line, UpgradeNodeView from, UpgradeNodeView to)> _lines = new();
    private readonly Subject<UpgradeData> _onNodeClicked = new();
    private readonly List<StageListRow> _stageRows = new();
    private readonly Subject<int> _onStageListPicked = new();
    private UpgradeNodeView _hoveredNode;
    private int _wood;
    private bool _isBuilt;
    private ILocalizationService _localization;
    private (int runWood, int requiredWood, bool canPrestige, bool isMaxed, string requiredStage)? _lastPrestige;
    private (string name, bool hasPrevious, bool hasNext)? _lastStage;

    public Observable<UpgradeData> OnNodeClicked => _onNodeClicked;
    public Observable<Unit> OnStartClicked => _startButton.OnClickAsObservable();
    public Observable<Unit> OnEndingConfirmed => _confirmYesButton.OnClickAsObservable();
    public Observable<Unit> OnEndingCanceled => _confirmNoButton.OnClickAsObservable();
    public Observable<Unit> OnPreviousStageClicked => _previousStageButton.OnClickAsObservable();
    public Observable<Unit> OnNextStageClicked => _nextStageButton.OnClickAsObservable();
    public Observable<Unit> OnPrestigeClicked => _prestigeButton.OnClickAsObservable();
    public Observable<Unit> OnPrestigeConfirmed => _prestigeYesButton.OnClickAsObservable();
    public Observable<Unit> OnPrestigeCanceled => _prestigeNoButton.OnClickAsObservable();
    public Observable<Unit> OnStageNameClicked => _stageNameButton.OnClickAsObservable();
    public Observable<int> OnStageListPicked => _onStageListPicked;
    public Observable<Unit> OnStageListClosed => _stageListCloseButton.OnClickAsObservable();

    private void Awake()
    {
        Build();
        _stageRowPrefab.gameObject.SetActive(false);
        _stageList.SetActive(false);
    }

    // 고정 글자와 강화 이름을 언어에 묶고, 언어가 바뀌면 코드가 쓴 글자(스테이지, REROOT 버튼)도 다시 그린다.
    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        foreach (UpgradeNodeView _node in GetComponentsInChildren<UpgradeNodeView>(true))
        {
            _node.SetLocalization(_localization);
        }

        _localization.Language.Skip(1).Subscribe(_ =>
        {
            if (_lastStage is { } _stage)
            {
                SetStage(_stage.name, _stage.hasPrevious, _stage.hasNext);
            }

            if (_lastPrestige is { } _prestige)
            {
                SetPrestige(_prestige.runWood, _prestige.requiredWood, _prestige.canPrestige, _prestige.isMaxed, _prestige.requiredStage);
            }
        }).AddTo(this);
    }

    private string T(string _english) => _localization != null ? _localization.Text(_english) : _english;

    private string F(string _englishFormat, params object[] _args) => _localization != null ? _localization.Format(_englishFormat, _args) : string.Format(_englishFormat, _args);

    public void ShowStageList(IReadOnlyList<StageListItem> _items)
    {
        // 줄은 필요한 만큼만 만들고 다음에 다시 쓴다.
        while (_stageRows.Count < _items.Count)
        {
            StageListRow _row = Instantiate(_stageRowPrefab, _stageRowRoot);
            int _index = _stageRows.Count;
            _row.OnClicked.Subscribe(_ => _onStageListPicked.OnNext(_index)).AddTo(_row);
            _stageRows.Add(_row);
        }

        for (int i = 0; i < _stageRows.Count; i++)
        {
            bool _isUsed = i < _items.Count;
            _stageRows[i].gameObject.SetActive(_isUsed);
            if (_isUsed)
            {
                _stageRows[i].Set(_items[i], T(_items[i].Name), T);
            }
        }

        HideTooltip();
        _stageList.SetActive(true);
    }

    public void HideStageList()
    {
        // 씬이 내려가며 이미 파괴된 뒤에 불릴 수 있다.
        if (this == null)
        {
            return;
        }

        _stageList.SetActive(false);
    }

    private void OnEnable()
    {
        _zoomAction.performed += HandleZoom;
        _zoomAction.Enable();
    }

    private void OnDisable()
    {
        _zoomAction.performed -= HandleZoom;
        _zoomAction.Disable();
        _canvasGroup.DOKill();
    }

    private void OnDestroy()
    {
        _onNodeClicked.Dispose();
        _onStageListPicked.Dispose();
    }

    public void Show()
    {
        gameObject.SetActive(true);
        HideTooltip();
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
        gameObject.SetActive(false);
    }

    public void SetWood(int _wood)
    {
        this._wood = _wood;
        // 옆에 목재 아이콘이 있으므로 숫자만 쓴다.
        _woodText.text = ShortNumber.Format(_wood);
    }

    public void SetPrestige(int _runWood, int _requiredWood, bool _canPrestige, bool _isMaxed, string _requiredStage)
    {
        _lastPrestige = (_runWood, _requiredWood, _canPrestige, _isMaxed, _requiredStage);
        float _ratio;
        if (_isMaxed)
        {
            _ratio = 1f;
            _prestigeText.text = T("FULLY REROOTED");
        }
        else if (_requiredStage != null)
        {
            // 스테이지를 아직 못 열었으면 진행 바는 비워 두고 어디까지 가야 하는지 알려 준다.
            _ratio = 0f;
            _prestigeText.text = _localization != null ? _localization.Format("REROOT  ·  Reach {0}", _localization.Text(_requiredStage)) : $"REROOT  ·  Reach {_requiredStage}";
        }
        else if (_canPrestige)
        {
            _ratio = 1f;
            _prestigeText.text = "REROOT";
        }
        else
        {
            _ratio = _requiredWood <= 0 ? 1f : Mathf.Clamp01((float)_runWood / _requiredWood);
            _prestigeText.text = $"REROOT  {ShortNumber.Format(_runWood)} / {ShortNumber.Format(_requiredWood)}";
        }

        _prestigeFill.anchorMax = new Vector2(_ratio, _prestigeFill.anchorMax.y);
        _prestigeButton.interactable = _canPrestige;
    }

    public void ShowPrestigeConfirm()
    {
        HideTooltip();
        _prestigeConfirm.SetActive(true);
    }

    public void HidePrestigeConfirm()
    {
        if (this == null || _prestigeConfirm == null)
        {
            return;
        }

        _prestigeConfirm.SetActive(false);
    }

    public void SetStage(string _stageName, bool _hasPrevious, bool _hasNext)
    {
        _lastStage = (_stageName, _hasPrevious, _hasNext);
        _stageText.text = T(_stageName);
        _previousStageButton.interactable = _hasPrevious;
        _nextStageButton.interactable = _hasNext;
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost, string _requiredStage)
    {
        Build();
        if (_upgrade == null || !_nodes.TryGetValue(_upgrade, out UpgradeNodeView _node))
        {
            return;
        }

        _node.SetState(_state, _level, _nextCost, _nextCost >= 0 && _nextCost <= _wood, _requiredStage);
        RefreshLines(_node);

        if (_hoveredNode == _node)
        {
            ShowTooltip(_node);
        }
    }

    public void PlayPurchased(UpgradeData _upgrade)
    {
        if (_upgrade != null && _nodes.TryGetValue(_upgrade, out UpgradeNodeView _node))
        {
            _node.PlayPurchased();
        }
    }

    public void PlayRejected(UpgradeData _upgrade)
    {
        if (_upgrade != null && _nodes.TryGetValue(_upgrade, out UpgradeNodeView _node))
        {
            _node.PlayRejected();
        }
    }

    public void ShowEndingConfirm()
    {
        HideTooltip();
        _endingConfirm.SetActive(true);
    }

    public void HideEndingConfirm()
    {
        if (this == null || _endingConfirm == null)
        {
            return;
        }

        _endingConfirm.SetActive(false);
    }

    // 처음 한 번: 자식 노드를 모으고 선행 관계마다 연결선을 만든다.
    // 패널이 꺼진 채로 시작해도 첫 SetNode에서 만들어지도록 Awake와 SetNode 양쪽에서 부른다.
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

    // 양 끝 노드가 모두 보일 때만 선을 보인다. 선행 강화를 샀으면(길이 열렸으면) 밝은 색으로 칠한다.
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

    private void HandleZoom(InputAction.CallbackContext _context)
    {
        float _scroll = _context.ReadValue<float>();
        if (Mathf.Approximately(_scroll, 0f) || _endingConfirm.activeSelf)
        {
            return;
        }

        float _zoom = Mathf.Clamp(_content.localScale.x + Mathf.Sign(_scroll) * _zoomStep, _minZoom, _maxZoom);
        _content.localScale = new Vector3(_zoom, _zoom, 1f);
    }

    private void ShowTooltip(UpgradeNodeView _node)
    {
        _hoveredNode = _node;
        UpgradeData _data = _node.Data;
        _tooltipTitle.text = T(_data.DisplayName);

        string _progress = _node.State switch
        {
            UpgradeNodeState.Maxed => "MAX",
            UpgradeNodeState.NeedsPrestige => F("Needs REROOT {0}   Cost {1}", _data.RequiredPrestiges, _node.NextCost.ToString("N0")),
            UpgradeNodeState.NeedsPreviousStage => F("Unlock {0} first   Cost {1}", T(_node.RequiredStage), _node.NextCost.ToString("N0")),
            _ => F("Lv {0}/{1}   Cost {2}", _node.Level, _data.MaxLevel, _node.NextCost.ToString("N0")),
        };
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
