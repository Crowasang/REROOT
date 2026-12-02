using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

// 맞은 자리 위로 떠오르는 대미지 숫자. 보통은 흰색, 치명타는 빨간색으로 크게 튀어나온다.
// 숫자는 자주 생기고 사라지므로 글자 오브젝트를 풀에 담아 재사용한다.
public class DamageNumberView : MonoBehaviour, IDamageNumberView
{
    [Tooltip("월드 위치를 화면 위치로 바꿀 카메라(화면을 그리는 Main Camera)")]
    [SerializeField] private Camera _worldCamera;
    [Tooltip("숫자를 놓을 화면 영역(이 오브젝트). 캔버스 전체를 덮게 둔다.")]
    [SerializeField] private RectTransform _area;
    [Tooltip("복제해서 쓰는 숫자 글자. 꺼 둔다.")]
    [SerializeField] private TMP_Text _template;

    [Header("위치")]
    [Tooltip("맞은 대상의 밑동에서 이만큼(m) 위에 숫자를 띄운다")]
    [SerializeField] private float _heightOffset = 1.6f;
    [Tooltip("겹치지 않게 좌우로 흩뿌리는 폭(px)")]
    [SerializeField] private float _jitter = 18f;

    [Header("보통")]
    [SerializeField] private Color _normalColor = new(1f, 1f, 1f);
    [SerializeField] private float _normalSize = 42f;

    [Header("치명타")]
    [SerializeField] private Color _criticalColor = new(1f, 0.32f, 0.25f);
    [SerializeField] private float _criticalSize = 64f;
    [Tooltip("치명타가 처음 튀어나올 때의 크기 배율")]
    [SerializeField] private float _criticalPopScale = 1.6f;

    [Header("움직임")]
    [SerializeField] private float _rise = 80f;
    [SerializeField] private float _duration = 0.75f;
    [Tooltip("전체 시간 중 이 비율이 지나면 흐려지기 시작한다")]
    [SerializeField, Range(0f, 1f)] private float _fadeStart = 0.5f;

    [Header("풀")]
    [SerializeField] private int _poolCapacity = 40;
    [SerializeField] private int _poolMaxSize = 120;

    private ObjectPool<TMP_Text> _pool;

    private void Awake()
    {
        _template.gameObject.SetActive(false);
        _pool = new ObjectPool<TMP_Text>(
            createFunc: () => Instantiate(_template, _area),
            actionOnGet: _text => _text.gameObject.SetActive(true),
            actionOnRelease: _text => _text.gameObject.SetActive(false),
            actionOnDestroy: _text => Destroy(_text.gameObject),
            defaultCapacity: _poolCapacity,
            maxSize: _poolMaxSize);
    }

    private void OnDestroy()
    {
        _pool?.Dispose();
    }

    public void Show(Vector3 _worldPosition, int _amount, bool _isCritical)
    {
        if (_worldCamera == null)
        {
            return;
        }

        Vector3 _screen = _worldCamera.WorldToScreenPoint(_worldPosition + Vector3.up * _heightOffset);
        if (_screen.z < 0f)
        {
            return;
        }

        // 화면 공간 오버레이 캔버스라 변환 카메라는 null이다.
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, _screen, null, out Vector2 _local))
        {
            return;
        }

        TMP_Text _text = _pool.Get();
        RectTransform _rect = _text.rectTransform;
        _rect.DOKill();
        _text.DOKill();

        _text.text = _isCritical ? $"{_amount:N0}!" : $"{_amount:N0}";
        _text.color = _isCritical ? _criticalColor : _normalColor;
        _text.fontSize = _isCritical ? _criticalSize : _normalSize;
        _rect.SetAsLastSibling();

        Vector2 _start = _local + new Vector2(Random.Range(-_jitter, _jitter), 0f);
        _rect.anchoredPosition = _start;
        _rect.localScale = Vector3.one * (_isCritical ? _criticalPopScale : 1f);

        Sequence _sequence = DOTween.Sequence().SetLink(_text.gameObject);
        _sequence.Join(_rect.DOAnchorPosY(_start.y + (_isCritical ? _rise * 1.3f : _rise), _duration).SetEase(Ease.OutCubic));
        _sequence.Join(_rect.DOScale(1f, _duration * 0.35f).SetEase(_isCritical ? Ease.OutBack : Ease.OutQuad));
        _sequence.Insert(_duration * _fadeStart, _text.DOFade(0f, _duration * (1f - _fadeStart)));
        _sequence.OnComplete(() => _pool.Release(_text));
    }
}
