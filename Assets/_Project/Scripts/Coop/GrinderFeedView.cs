using System.Collections.Generic;
using DG.Tweening;
using R3;
using UnityEngine;

// 분쇄기에 목재를 넣고 가는 연출(모든 화면). 실제 양은 서버가 정하고, 이 뷰는 보이기만 한다.
// - 넣기: GrinderMachine이 알려 주면 통나무가 플레이어 손에서 투입구로 포물선을 그리며 날아간다.
// - 갈기: 안에 든 양이 줄 때마다 통나무 하나가 투입구 입구에서 롤러 쪽으로 천천히 가라앉으며 작아진다.
// 통나무는 풀에서 꺼내 쓰고 다 쓰면 끈다.
public class GrinderFeedView : MonoBehaviour
{
    [SerializeField] private GrinderMachine _machine;
    [Tooltip("날아갈 통나무 모양(더미 칸 하나를 복제해 쓴다). 꺼진 채로 둔다.")]
    [SerializeField] private GameObject _logTemplate;
    [Tooltip("던진 통나무가 떨어지는 곳(투입구 위)")]
    [SerializeField] private Transform _feedTarget;
    [Tooltip("갈리는 통나무가 가라앉기 시작하는 곳(투입구 더미 높이)")]
    [SerializeField] private Transform _grindStart;
    [Tooltip("갈리는 통나무가 사라지는 곳(롤러 사이)")]
    [SerializeField] private Transform _grindEnd;
    [Tooltip("통나무 하나가 갈려 들어가는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _grindSeconds = 0.9f;
    [Tooltip("포물선 높이")]
    [SerializeField, Min(0f)] private float _jumpPower = 1.2f;
    [Tooltip("한 번에 여러 개를 넣으면 이 간격(초)으로 나눠 던진다")]
    [SerializeField, Min(0f)] private float _stagger = 0.08f;
    [Tooltip("한 번에 그릴 최대 개수(많이 넣어도 연출은 이만큼만)")]
    [SerializeField, Min(1)] private int _maxPerFeed = 4;

    private readonly Stack<Transform> _pool = new();
    private readonly List<Transform> _active = new();
    private Vector3 _baseLocalScale = Vector3.one;
    private bool _hasBaseScale;

    private void Awake()
    {
        // 양이 줄면(갈림) 줄어든 만큼 가라앉는 통나무를 보인다. REROOT로 한꺼번에 비면 최대 개수만.
        _machine.StoredView
            .Pairwise()
            .Where(_pair => _pair.Current < _pair.Previous)
            .Subscribe(_pair => PlayGrind(_pair.Previous - _pair.Current))
            .AddTo(this);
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

    /// <summary>_count개의 통나무를 _from에서 투입구로 _duration초 동안 던진다.</summary>
    public void Play(Vector3 _from, int _count, float _duration)
    {
        if (_logTemplate == null || _feedTarget == null || _count <= 0)
        {
            return;
        }

        Vector3 _to = _feedTarget.position;
        int _shown = Mathf.Min(_count, _maxPerFeed);
        for (int i = 0; i < _shown; i++)
        {
            Transform _log = Get();
            _log.position = _from;
            _log.rotation = Random.rotation;
            _log.gameObject.SetActive(true);

            float _delay = i * _stagger;
            DOTween.Sequence()
                .SetDelay(_delay)
                .Append(_log.DOJump(_to, _jumpPower, 1, _duration).SetEase(Ease.Linear))
                .Join(_log.DORotate(new Vector3(360f, 180f, 0f), _duration, RotateMode.LocalAxisAdd))
                .SetTarget(_log)
                .OnComplete(() => Release(_log));
        }
    }

    private void PlayGrind(int _count)
    {
        if (_logTemplate == null || _grindStart == null || _grindEnd == null || _count <= 0)
        {
            return;
        }

        Vector3 _top = _grindStart.position;
        Vector3 _bottom = _grindEnd.position;
        int _shown = Mathf.Min(_count, _maxPerFeed);
        for (int i = 0; i < _shown; i++)
        {
            Transform _log = Get();
            _log.position = _top;
            _log.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f);
            _log.gameObject.SetActive(true);

            DOTween.Sequence()
                .SetDelay(i * _stagger)
                .Append(_log.DOMove(_bottom, _grindSeconds).SetEase(Ease.InSine))
                .Join(_log.DOScale(_log.localScale * 0.2f, _grindSeconds).SetEase(Ease.InQuad))
                .Join(_log.DOShakeRotation(_grindSeconds, new Vector3(0f, 25f, 0f), 12, 90f, false))
                .SetTarget(_log)
                .OnComplete(() => Release(_log));
        }
    }

    private Transform Get()
    {
        Transform _log = _pool.Count > 0 ? _pool.Pop() : Instantiate(_logTemplate, transform, true).transform;
        if (!_hasBaseScale)
        {
            _baseLocalScale = _log.localScale;
            _hasBaseScale = true;
        }

        _log.localScale = _baseLocalScale;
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
