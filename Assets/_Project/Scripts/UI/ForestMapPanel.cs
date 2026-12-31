using System.Collections.Generic;
using System.Globalization;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

// 숲 지도 창 뷰(M). 가운데 큰 정사각 지도(RawImage) 위에 분쇄기·세계수·나·다른 사람·찾은 유물 표시를 올린다.
// 휠로 배율을 바꾼다(그림에서 보여 줄 부분만 바뀐다). 표시는 지도 칸 안 0~1 좌표를 앵커로 둔다. 다른 사람·유물 표시는 개수만큼 본보기를 복사해 다시 쓴다.
public class ForestMapPanel : MonoBehaviour, IForestMapView
{
    public const string FELLED_FORMAT = "Felled {0}%";
    public const string TREES_LEFT_FORMAT = "Trees left {0}";

    [SerializeField] private GameObject _window;
    [SerializeField] private RawImage _map;
    [SerializeField] private TMP_Text _felledText;
    [SerializeField] private TMP_Text _treesLeftText;

    [Header("표시")]
    [SerializeField] private RectTransform _grinderMarker;
    [SerializeField] private RectTransform _worldTreeMarker;
    [SerializeField] private RectTransform _meMarker;
    [Tooltip("다른 사람 표시 본보기(꺼 둔다)")]
    [SerializeField] private RectTransform _otherTemplate;
    [Tooltip("찾은 유물 표시 본보기(꺼 둔다)")]
    [SerializeField] private RectTransform _relicTemplate;

    [Header("입력")]
    [SerializeField] private InputAction _toggleAction = new("ToggleForestMap", InputActionType.Button, "<Keyboard>/m");
    [SerializeField] private InputAction _cancelAction = new("CloseForestMap", InputActionType.Button, "<Keyboard>/escape");
    [SerializeField] private InputAction _zoomAction = new("ZoomForestMap", InputActionType.PassThrough, "<Mouse>/scroll/y");

    private readonly Subject<Unit> _onToggleRequested = new();
    private readonly Subject<Unit> _onCancelRequested = new();
    private readonly Subject<int> _onZoomRequested = new();
    private readonly List<RectTransform> _others = new();
    private readonly List<RectTransform> _relics = new();
    private ILocalizationService _localization;

    public Observable<Unit> OnToggleRequested => _onToggleRequested;
    public Observable<Unit> OnCancelRequested => _onCancelRequested;
    public Observable<int> OnZoomRequested => _onZoomRequested;

    [Inject]
    public void Construct(ILocalizationService _localization, IKeyBindings _keys)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _keys.Version.Subscribe(_ => _toggleAction.ApplyBindingOverride(0, _keys.PathOf(KeyAction.Map))).AddTo(this);
    }

    private void OnEnable()
    {
        _toggleAction.performed += HandleToggle;
        _cancelAction.performed += HandleCancel;
        _zoomAction.performed += HandleZoom;
        _toggleAction.Enable();
        _cancelAction.Enable();
        _zoomAction.Enable();
    }

    private void OnDisable()
    {
        _toggleAction.performed -= HandleToggle;
        _cancelAction.performed -= HandleCancel;
        _zoomAction.performed -= HandleZoom;
        _toggleAction.Disable();
        _cancelAction.Disable();
        _zoomAction.Disable();
    }

    private void OnDestroy()
    {
        _onToggleRequested.Dispose();
        _onCancelRequested.Dispose();
        _onZoomRequested.Dispose();
    }

    public void Show()
    {
        _window.SetActive(true);
    }

    public void Hide()
    {
        // 씬이 내려가며 이미 파괴된 뒤에 불릴 수 있다.
        if (this == null)
        {
            return;
        }

        _window.SetActive(false);
    }

    public void SetMap(Texture2D _texture)
    {
        _map.texture = _texture;
    }

    public void SetView(Rect _view)
    {
        _map.uvRect = _view;
    }

    public void SetStats(float _felledPercent, int _treesLeft)
    {
        string _percent = _felledPercent.ToString("0.0", CultureInfo.InvariantCulture);
        string _left = _treesLeft.ToString("N0", CultureInfo.InvariantCulture);
        _felledText.text = _localization != null ? _localization.Format(FELLED_FORMAT, _percent) : string.Format(FELLED_FORMAT, _percent);
        _treesLeftText.text = _localization != null ? _localization.Format(TREES_LEFT_FORMAT, _left) : string.Format(TREES_LEFT_FORMAT, _left);
    }

    public void SetMarkers(Vector2 _grinder, Vector2 _worldTree, Vector2 _me, float _meYaw, IReadOnlyList<Vector2> _otherPositions, IReadOnlyList<Vector2> _relicPositions)
    {
        Place(_grinderMarker, _grinder);
        Place(_worldTreeMarker, _worldTree);
        Place(_meMarker, _me);
        _meMarker.localRotation = Quaternion.Euler(0f, 0f, _meYaw);
        PlaceAll(_others, _otherTemplate, _otherPositions);
        PlaceAll(_relics, _relicTemplate, _relicPositions);
    }

    private static void Place(RectTransform _marker, Vector2 _position)
    {
        _marker.anchorMin = _position;
        _marker.anchorMax = _position;
        _marker.anchoredPosition = Vector2.zero;
    }

    private static void PlaceAll(List<RectTransform> _pool, RectTransform _template, IReadOnlyList<Vector2> _positions)
    {
        while (_pool.Count < _positions.Count)
        {
            RectTransform _copy = Instantiate(_template, _template.parent);
            _pool.Add(_copy);
        }

        for (int i = 0; i < _pool.Count; i++)
        {
            bool _isUsed = i < _positions.Count;
            _pool[i].gameObject.SetActive(_isUsed);
            if (_isUsed)
            {
                Place(_pool[i], _positions[i]);
            }
        }
    }

    private void HandleToggle(InputAction.CallbackContext _context)
    {
        _onToggleRequested.OnNext(Unit.Default);
    }

    private void HandleZoom(InputAction.CallbackContext _context)
    {
        float _scroll = _context.ReadValue<float>();
        if (_window.activeSelf && _scroll != 0f)
        {
            _onZoomRequested.OnNext(_scroll > 0f ? 1 : -1);
        }
    }

    private void HandleCancel(InputAction.CallbackContext _context)
    {
        if (_window.activeSelf)
        {
            _onCancelRequested.OnNext(Unit.Default);
        }
    }
}
