using System.Collections.Generic;
using R3;
using UnityEngine;

// 분쇄기에 목재를 넣는 연출(모든 화면). 실제 양은 서버가 정하고, 이 뷰는 보이기만 한다.
// GrinderMachine이 알려 주면 통나무가 넣은 사람의 등(가방)에서 어깨 위로 솟아 투입구로 떨어진다(갈리는 연출은 없다).
// 넣은 본인 화면은 머리 위 뒤에서 출발해 화면 위쪽으로 넘어와 투입구로 떨어진다(눈높이로 지나가면 눈앞에서 튀어나와 보인다).
// 통나무 자리는 FeedLogFlight가 시각으로 계산하고 FlyingLogDrawer가 그린다(오브젝트·트윈을 만들지 않는다). 동시에 날아가는 개수를 제한한다.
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
    [Tooltip("동시에 날아가는 최대 개수(넘으면 새 통나무는 그리지 않는다)")]
    [SerializeField, Min(1)] private int _maxActive = 24;

    private readonly List<FeedLogFlight> _active = new();
    private Vector3 _logScale = Vector3.one;
    private FlyingLogDrawer _drawer;
    private int _side = 1;

    private void Awake()
    {
        if (_logTemplate == null)
        {
            return;
        }

        _drawer = new FlyingLogDrawer(_logTemplate.GetComponent<MeshFilter>().sharedMesh,
            _logTemplate.GetComponent<MeshRenderer>().sharedMaterial, _logTemplate.layer, true);
        _logScale = _logTemplate.transform.lossyScale;
        _active.Capacity = _maxActive;
        Observable.EveryUpdate(UnityFrameProvider.PreLateUpdate).Subscribe(_ => DrawActive()).AddTo(this);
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
            _side = -_side;
            _active.Add(new FeedLogFlight(_back + _body.right * (_shoulderOffset * _side), _to, Random.rotation, _logScale, _startScale,
                Time.time + i * _stagger, _duration, _jumpPower, _growPortion));
        }
    }

    private void DrawActive()
    {
        float _now = Time.time;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            if (_active[i].IsDone(_now))
            {
                // 순서는 상관없으므로 마지막 것을 옮겨 채운다.
                _active[i] = _active[^1];
                _active.RemoveAt(_active.Count - 1);
            }
            else if (_active[i].TryGetMatrix(_now, out Matrix4x4 _matrix))
            {
                _drawer.Draw(_matrix);
            }
        }
    }
}
