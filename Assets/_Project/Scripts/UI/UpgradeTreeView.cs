using System.Collections.Generic;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 강화 트리 그리기(지금 쓰는 화면 없음, 트리형 창을 다시 쓸 때를 위해 남김). 자식으로 놓인 노드(UpgradeNodeView)를 모아 선행 관계대로 연결선을 긋고, 툴팁을 띄운다.
// 노드 자리는 프리팹에 놓여 있다(갈래마다 밑에서 위로 한 칸씩. 처음 배치는 빌더 메뉴가 한다). 구매 판단은 프레젠터가 한다.
public class UpgradeTreeView : MonoBehaviour
{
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

    private readonly Dictionary<UpgradeData, UpgradeNodeView> _nodes = new();
    private readonly List<(Image line, UpgradeNodeView from, UpgradeNodeView to)> _lines = new();
    private readonly Subject<UpgradeData> _onNodeClicked = new();
    private UpgradeNodeView _hoveredNode;
    private ILocalizationService _localization;
    private long _balance;
    private bool _isBuilt;

    public Observable<UpgradeData> OnNodeClicked => _onNodeClicked;

    private void Awake()
    {
        Build();
        _linePrefab.gameObject.SetActive(false);
        HideTooltip();
    }

    private void OnDestroy()
    {
        _onNodeClicked.Dispose();
    }

    public void SetLocalization(ILocalizationService _localization)
    {
        this._localization = _localization;
        foreach (UpgradeNodeView _node in GetComponentsInChildren<UpgradeNodeView>(true))
        {
            _node.SetLocalization(_localization);
        }
    }

    /// <summary>노드의 "살 수 있음" 표시에 쓰는 잔액(돈 또는 씨앗). SetNode보다 먼저 부른다.</summary>
    public void SetBalance(long _balance)
    {
        this._balance = _balance;
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost)
    {
        Build();
        if (_upgrade == null || !_nodes.TryGetValue(_upgrade, out UpgradeNodeView _node))
        {
            return;
        }

        _node.SetState(_state, _level, _nextCost, _nextCost >= 0 && _nextCost <= _balance);
        RefreshLines(_node);

        if (_hoveredNode == _node)
        {
            ShowTooltip(_node);
        }
    }

    public void PlayPurchased(UpgradeData _upgrade)
    {
        if (_upgrade != null && _nodes.TryGetValue(_upgrade, out UpgradeNodeView _node) && isActiveAndEnabled)
        {
            _node.PlayPurchased();
        }
    }

    public void PlayRejected(UpgradeData _upgrade)
    {
        if (_upgrade != null && _nodes.TryGetValue(_upgrade, out UpgradeNodeView _node) && isActiveAndEnabled)
        {
            _node.PlayRejected();
        }
    }

    public void HideTooltip()
    {
        _hoveredNode = null;
        if (_tooltip != null)
        {
            _tooltip.gameObject.SetActive(false);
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
}
