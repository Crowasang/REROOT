using System.Collections.Generic;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 환생 스킬창 뷰. 환생한 직후 열려 세계수의 씨앗으로 영구 강화를 산다.
// 노드는 일반 강화와 같은 UpgradeNodeView를 자식으로 배치해 쓴다(비용 아이콘만 씨앗). 구매 판단은 PrestigeState가 한다.
public class PrestigeTreePanel : MonoBehaviour, IPrestigeView
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 0.3f;

    [Header("노드")]
    [Tooltip("영구 강화 노드(UpgradeNodeView)를 자식으로 두는 곳")]
    [SerializeField] private RectTransform _nodeRoot;

    [Header("글자·버튼")]
    [SerializeField] private TMP_Text _seedText;
    [SerializeField] private TMP_Text _countText;
    [SerializeField] private Button _continueButton;

    [Header("툴팁")]
    [SerializeField] private RectTransform _tooltip;
    [SerializeField] private TMP_Text _tooltipTitle;
    [SerializeField] private TMP_Text _tooltipBody;
    [SerializeField] private Vector2 _tooltipOffset = new(0f, 120f);

    private readonly Dictionary<UpgradeData, UpgradeNodeView> _nodes = new();
    private readonly Subject<UpgradeData> _onNodeClicked = new();
    private UpgradeNodeView _hoveredNode;
    private int _seeds;
    private bool _isBuilt;
    private ILocalizationService _localization;

    public Observable<UpgradeData> OnNodeClicked => _onNodeClicked;
    public Observable<Unit> OnContinueClicked => _continueButton.OnClickAsObservable();

    // 고정 글자와 영구 강화 이름을 언어에 묶는다.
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

    private string T(string _english) => _localization != null ? _localization.Text(_english) : _english;

    private void Awake()
    {
        Build();
    }

    private void OnDisable()
    {
        _canvasGroup.DOKill();
    }

    private void OnDestroy()
    {
        _onNodeClicked.Dispose();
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

    public void SetSeeds(int _seeds)
    {
        this._seeds = _seeds;
        _seedText.text = $"{_seeds:N0}";
    }

    public void SetPrestigeCount(int _count, int _max)
    {
        _countText.text = $"REROOT {_count} / {_max}";
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost)
    {
        Build();
        if (_upgrade == null || !_nodes.TryGetValue(_upgrade, out UpgradeNodeView _node))
        {
            return;
        }

        _node.SetState(_state, _level, _nextCost, _nextCost >= 0 && _nextCost <= _seeds);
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

    // 처음 한 번: 자식 노드를 모은다. 패널이 꺼진 채로 시작해도 첫 SetNode에서 모이도록 Awake와 SetNode 양쪽에서 부른다.
    private void Build()
    {
        if (_isBuilt)
        {
            return;
        }

        _isBuilt = true;
        foreach (UpgradeNodeView _node in _nodeRoot.GetComponentsInChildren<UpgradeNodeView>(true))
        {
            if (_node.Data == null || !_nodes.TryAdd(_node.Data, _node))
            {
                continue;
            }

            _node.OnClicked.Subscribe(_onNodeClicked.OnNext).AddTo(this);
            _node.OnHoverStarted.Subscribe(ShowTooltip).AddTo(this);
            _node.OnHoverEnded.Where(_ended => _ended == _hoveredNode).Subscribe(_ => HideTooltip()).AddTo(this);
        }
    }

    private void ShowTooltip(UpgradeNodeView _node)
    {
        _hoveredNode = _node;
        UpgradeData _data = _node.Data;
        _tooltipTitle.text = T(_data.DisplayName);
        // 영구 강화는 2단계까지 있어서 지금 단계도 보여준다.
        string _progress = _node.State == UpgradeNodeState.Maxed
            ? "MAX"
            : (_localization != null ? _localization.Format("Lv {0}/{1}   Cost {2} Seed", _node.Level, _data.MaxLevel, _node.NextCost.ToString("N0")) : $"Lv {_node.Level}/{_data.MaxLevel}   Cost {_node.NextCost:N0} Seed");
        _tooltipBody.text = string.IsNullOrEmpty(_data.Description) ? _progress : $"{T(_data.Description)}\n{_progress}";
        _tooltip.position = _node.Rect.position + (Vector3)(_tooltipOffset * _nodeRoot.lossyScale.x);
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
