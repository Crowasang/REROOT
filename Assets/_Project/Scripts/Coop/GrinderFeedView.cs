using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

// 분쇄기에 목재를 넣는 연출(모든 화면). 실제 양은 서버가 정하고, 이 뷰는 보이기만 한다.
// GrinderMachine이 알려 주면 통나무가 넣은 사람의 등(가방)에서 어깨 위로 솟아 투입구로 떨어진다(갈리는 연출은 없다).
// 넣은 본인 화면은 머리 위 뒤에서 출발해 화면 위쪽으로 넘어와 투입구로 떨어진다(눈높이로 지나가면 눈앞에서 튀어나와 보인다).
// 통나무는 풀에서 꺼내 쓰고(처음에 미리 만들어 둔다), 동시에 날아가는 개수를 제한한다.
public class GrinderFeedView : MonoBehaviour
{
    [Tooltip("날아갈 통나무 모양. 꺼진 채로 둔다.")]
    [SerializeField] private GameObject _logTemplate;
    [Tooltip("던진 통나무가 떨어지는 곳(투입구 위)")]
    [SerializeField] private Transform _feedTarget;
    [Tooltip("포물선 높이")]
    [SerializeField, Min(0f)] private float _jumpPower = 1.2f;
    [Tooltip("한 번에 여러 개를 넣으면 이 간격(초)으로 나눠 던진다")]
    [SerializeField, Min(0f)] private float _stagger = 0.08f;
    [Tooltip("한 번에 그릴 최대 개수(많이 넣어도 연출은 이만큼만)")]
    [SerializeField, Min(1)] private int _maxPerFeed = 4;

    [Header("등에서 출발")]
    [Tooltip("출발 높이(플레이어 발밑 기준, 가방 높이)")]
    [SerializeField] private float _backHeight = 1.3f;
    [Tooltip("몸 뒤로 떨어진 거리(카메라 뒤라 내 화면에서는 처음에 안 보인다)")]
    [SerializeField, Min(0f)] private float _backOffset = 0.45f;
    [Tooltip("좌우 어깨 쪽으로 벌리는 거리(통나무마다 왼쪽·오른쪽을 번갈아)")]
    [SerializeField, Min(0f)] private float _shoulderOffset = 0.3f;
    [Tooltip("출발할 때 크기 배율(작게 시작해 커진다)")]
    [SerializeField, Range(0.05f, 1f)] private float _startScale = 0.3f;
    [Tooltip("넣은 본인 화면의 출발 높이(발밑 기준). 눈(1.6)보다 높아야 화면 위쪽으로 넘어온다")]
    [SerializeField] private float _localBackHeight = 2.3f;
    [Tooltip("비행 시간 중 원래 크기로 커지는 비율")]
    [SerializeField, Range(0.05f, 1f)] private float _growPortion = 0.35f;

    [Header("성능")]
    [Tooltip("시작할 때 미리 만들어 두는 통나무 수(처음 넣을 때 한꺼번에 만들지 않게)")]
    [SerializeField, Min(0)] private int _prewarmCount = 16;
    [Tooltip("동시에 날아가는 최대 개수(넘으면 새 통나무는 그리지 않는다)")]
    [SerializeField, Min(1)] private int _maxActive = 24;

    private readonly Stack<Transform> _pool = new();
    private readonly List<Transform> _active = new();
    private Vector3 _baseLocalScale = Vector3.one;
    private bool _hasBaseScale;
    private int _side = 1;

    private void Awake()
    {
        if (_logTemplate == null)
        {
            return;
        }

        for (int i = 0; i < _prewarmCount; i++)
        {
            Transform _log = Create();
            _pool.Push(_log);
        }
    }

    private void OnDestroy()
    {
        foreach (Transform _log in _active)
        {
            if (_log != null)
            {
                _log.DOKill();
            }
        }
    }

    /// <summary>_count개의 통나무를 _body의 등(가방)에서 투입구로 _duration초 동안 던진다.</summary>
    public void Play(Transform _body, int _count, float _duration, bool _isLocal)
    {
        if (_logTemplate == null || _feedTarget == null || _body == null || _count <= 0)
        {
            return;
        }

        Vector3 _to = _feedTarget.position;
        Vector3 _back = _body.position + Vector3.up * (_isLocal ? _localBackHeight : _backHeight) - _body.forward * _backOffset;
        int _shown = Mathf.Min(_count, _maxPerFeed, _maxActive - _active.Count);
        for (int i = 0; i < _shown; i++)
        {
            Transform _log = Get();
            _side = -_side;
            _log.position = _back + _body.right * (_shoulderOffset * _side);
            _log.rotation = Random.rotation;
            _log.localScale = _baseLocalScale * _startScale;
            _log.gameObject.SetActive(true);

            float _delay = i * _stagger;
            DOTween.Sequence()
                .SetDelay(_delay)
                .Append(_log.DOJump(_to, _jumpPower, 1, _duration).SetEase(Ease.Linear))
                .Join(_log.DORotate(new Vector3(360f, 180f, 0f), _duration, RotateMode.LocalAxisAdd))
                .Join(_log.DOScale(_baseLocalScale, _duration * _growPortion).SetEase(Ease.OutQuad))
                .SetTarget(_log)
                .OnComplete(() => Release(_log));
        }
    }

    private Transform Create()
    {
        Transform _log = Instantiate(_logTemplate, transform, true).transform;
        if (!_hasBaseScale)
        {
            _baseLocalScale = _log.localScale;
            _hasBaseScale = true;
        }

        // 작은 통나무가 잠깐 나는 것이라 그림자는 그리지 않는다.
        foreach (Renderer _renderer in _log.GetComponentsInChildren<Renderer>(true))
        {
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        _log.gameObject.SetActive(false);
        return _log;
    }

    private Transform Get()
    {
        Transform _log = _pool.Count > 0 ? _pool.Pop() : Create();
        _active.Add(_log);
        return _log;
    }

    private void Release(Transform _log)
    {
        _log.gameObject.SetActive(false);
        _active.Remove(_log);
        _pool.Push(_log);
    }
}
