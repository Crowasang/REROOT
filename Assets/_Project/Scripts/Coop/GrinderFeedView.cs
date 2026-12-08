using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// 분쇄기에 목재를 넣는 연출(모든 화면). 실제 양은 서버가 정하고, 이 뷰는 보이기만 한다.
// GrinderMachine이 알려 주면 통나무가 플레이어 손에서 투입구로 포물선을 그리며 날아간다(갈리는 연출은 없다).
// 통나무는 풀에서 꺼내 쓰고 다 쓰면 끈다.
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

    private readonly Stack<Transform> _pool = new();
    private readonly List<Transform> _active = new();
    private Vector3 _baseLocalScale = Vector3.one;
    private bool _hasBaseScale;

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
