using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 스킬트리의 노드 하나. 트리 프리팹 안에 직접 배치하고 강화 데이터를 연결한다.
public class UpgradeNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private UpgradeData _data;
    [SerializeField] private Button _button;
    [SerializeField] private Image _frame;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _infoText;

    [Header("상태별 색")]
    [SerializeField] private Color _affordableColor = new(0.55f, 0.85f, 0.45f);
    [SerializeField] private Color _tooExpensiveColor = new(0.45f, 0.45f, 0.45f);
    [SerializeField] private Color _ownedColor = new(0.9f, 0.85f, 0.6f);
    [SerializeField] private Color _maxedColor = new(1f, 0.75f, 0.2f);
    [SerializeField] private Color _costColor = Color.white;
    [SerializeField] private Color _notEnoughCostColor = new(0.95f, 0.4f, 0.35f);

    [Header("연출")]
    [SerializeField] private float _punchScale = 0.15f;
    [SerializeField] private float _punchDuration = 0.25f;
    [SerializeField] private float _shakeStrength = 8f;
    [SerializeField] private float _shakeDuration = 0.3f;

    private readonly Subject<UpgradeData> _onClicked = new();
    private readonly Subject<UpgradeNodeView> _onHoverStarted = new();
    private readonly Subject<UpgradeNodeView> _onHoverEnded = new();
    private RectTransform _rect;
    private Vector2 _restPosition;

    public UpgradeData Data => _data;
    public RectTransform Rect => _rect != null ? _rect : _rect = (RectTransform)transform;
    public UpgradeNodeState State { get; private set; } = UpgradeNodeState.Hidden;
    public int Level { get; private set; }
    public int NextCost { get; private set; } = -1;
    public Observable<UpgradeData> OnClicked => _onClicked;
    public Observable<UpgradeNodeView> OnHoverStarted => _onHoverStarted;
    public Observable<UpgradeNodeView> OnHoverEnded => _onHoverEnded;

    private void Awake()
    {
        _restPosition = Rect.anchoredPosition;
        _button.OnClickAsObservable().Subscribe(_ => _onClicked.OnNext(_data)).AddTo(this);

        if (_data != null)
        {
            _nameText.text = _data.DisplayName;
            if (_icon != null)
            {
                // 아이콘이 아직 없는 강화는 이름과 비용만 보여준다.
                _icon.sprite = _data.Icon;
                _icon.enabled = _data.Icon != null;
            }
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
        _onHoverStarted.OnNext(this);
    }

    public void OnPointerExit(PointerEventData _eventData)
    {
        _onHoverEnded.OnNext(this);
    }

    /// <summary>상태를 그린다. canAfford: 다음 비용을 지금 낼 수 있는지(비용 글자 색).</summary>
    public void SetState(UpgradeNodeState _state, int _level, int _nextCost, bool _canAfford)
    {
        State = _state;
        Level = _level;
        NextCost = _nextCost;

        bool _visible = _state != UpgradeNodeState.Hidden;
        if (gameObject.activeSelf != _visible)
        {
            gameObject.SetActive(_visible);
        }

        if (!_visible)
        {
            return;
        }

        _frame.color = _state switch
        {
            UpgradeNodeState.Affordable => _affordableColor,
            UpgradeNodeState.Owned => _ownedColor,
            UpgradeNodeState.Maxed => _maxedColor,
            _ => _tooExpensiveColor,
        };

        if (_state == UpgradeNodeState.Maxed)
        {
            _infoText.text = "MAX";
            _infoText.color = _maxedColor;
            return;
        }

        string _cost = $"{_nextCost}";
        _infoText.text = _level > 0 ? $"Lv {_level}/{_data.MaxLevel}  {_cost}" : _cost;
        _infoText.color = _canAfford ? _costColor : _notEnoughCostColor;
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
}
