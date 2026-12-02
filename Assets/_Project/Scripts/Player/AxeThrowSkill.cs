using System.Collections.Generic;
using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 환생 영구 강화 "도끼 날리기". 휘두르기가 맞는 순간 확률로 도끼를 앞으로 던진다.
// 도끼는 바라보던 방향으로 날아갔다가 플레이어에게 돌아오며, 가는 길·오는 길에 지나는 나무를 한 번씩 벤다.
// 확률(AxeThrowChance)이 0이면(강화를 안 샀으면) 아무 일도 하지 않는다.
[RequireComponent(typeof(PlayerAttack))]
public class AxeThrowSkill : MonoBehaviour, IDamageSource
{
    [Tooltip("날아가는 도끼 모델(콜라이더 없는 보기용)")]
    [SerializeField] private GameObject _axePrefab;
    [Tooltip("모델 기본 회전. 도끼날이 바닥과 나란히 눕도록 맞춘다(그 상태로 세로축을 중심으로 돈다).")]
    [SerializeField] private Vector3 _modelRotation = new(90f, 0f, 0f);
    [Tooltip("손에 든 도끼(1)보다 조금 크게 해서 멀리서도 보이게 한다.")]
    [SerializeField, Min(0.01f)] private float _modelScale = 1.3f;

    private readonly Subject<DamageHit> _onDamageDealt = new();
    private readonly DamageableQuery _query = new();
    private readonly List<IDamageable> _found = new();
    private ObjectPool<ThrownAxe> _pool;
    private PlayerStats _stats;

    public Observable<DamageHit> OnDamageDealt => _onDamageDealt;

    [Inject]
    public void Construct(PlayerStats _stats)
    {
        this._stats = _stats;
    }

    private void Awake()
    {
        _pool = new ObjectPool<ThrownAxe>(CreateAxe, _axe => _axe.Visual.SetActive(true), ReleaseAxe, DestroyAxe);
    }

    private void Start()
    {
        GetComponent<PlayerAttack>().OnSwingHit.Subscribe(OnSwingHit).AddTo(this);
    }

    private void OnDestroy()
    {
        _pool?.Clear();
        _onDamageDealt.Dispose();
    }

    private void OnSwingHit(SwingHit _hit)
    {
        if (_stats == null || _axePrefab == null || Random.value >= _stats.AxeThrowChance.CurrentValue)
        {
            return;
        }

        PlayerStatsData _data = _stats.Data;
        Vector3 _height = Vector3.up * _stats.AttackHeight.CurrentValue;
        ThrownAxe _axe = _pool.Get();
        _axe.Start = _hit.Origin + _height;
        _axe.Far = _hit.Origin + _hit.Direction * _data.AxeThrowRange + _height;
        _axe.Spin = 0f;
        Step(_axe, 0f);

        // 경로에 이미 감속·가속이 들어 있어 트윈은 선형으로 돌린다. 일시정지(timeScale 0)면 같이 멈춘다.
        DOVirtual.Float(0f, 1f, _data.AxeThrowDuration, _t => Step(_axe, _t))
            .SetEase(Ease.Linear)
            .SetLink(gameObject)
            .OnComplete(() => _pool.Release(_axe));
    }

    // 도끼를 옮기고 돌린 뒤, 지금 구간(가는 길/오는 길)에서 아직 안 맞은 대상을 벤다.
    private void Step(ThrownAxe _axe, float _t)
    {
        Vector3 _returnPoint = transform.position + Vector3.up * _stats.AttackHeight.CurrentValue;
        Vector3 _position = ThrownAxePath.Position(_axe.Start, _axe.Far, _returnPoint, _t);
        _axe.Spin += _stats.Data.AxeThrowSpin * Time.deltaTime;
        _axe.Visual.transform.SetPositionAndRotation(_position, Quaternion.AngleAxis(_axe.Spin, Vector3.up));

        HashSet<IDamageable> _alreadyHit = ThrownAxePath.IsReturning(_t) ? _axe.BackHits : _axe.OutHits;
        _query.Collect(_position, _stats.Data.AxeThrowRadius, _found);
        foreach (IDamageable _target in _found)
        {
            if (_alreadyHit.Add(_target))
            {
                _onDamageDealt.OnNext(PlayerHit.Deal(_target, _stats.Damage.CurrentValue, _stats.CritChance.CurrentValue, _stats.CritMultiplier, _position));
            }
        }

        _found.Clear();
    }

    // 빈 부모 아래에 모델을 눕혀 두고, 모델 피벗이 손잡이 끝이어도 메시 중심이 회전축에 오도록 옮긴다.
    private ThrownAxe CreateAxe()
    {
        var _visual = new GameObject("ThrownAxe");
        GameObject _model = Instantiate(_axePrefab, _visual.transform);
        _model.transform.localRotation = Quaternion.Euler(_modelRotation);
        _model.transform.localScale = Vector3.one * _modelScale;
        Renderer _renderer = _model.GetComponentInChildren<Renderer>();
        if (_renderer != null)
        {
            _model.transform.localPosition = -_renderer.bounds.center;
        }

        return new ThrownAxe(_visual);
    }

    private static void ReleaseAxe(ThrownAxe _axe)
    {
        if (_axe.Visual != null)
        {
            _axe.Visual.SetActive(false);
        }

        _axe.OutHits.Clear();
        _axe.BackHits.Clear();
    }

    private static void DestroyAxe(ThrownAxe _axe)
    {
        if (_axe.Visual != null)
        {
            Destroy(_axe.Visual);
        }
    }

    // 날아가는 도끼 하나의 상태. 풀에서 재사용한다.
    private sealed class ThrownAxe
    {
        public readonly GameObject Visual;
        public readonly HashSet<IDamageable> OutHits = new();
        public readonly HashSet<IDamageable> BackHits = new();
        public Vector3 Start;
        public Vector3 Far;
        public float Spin;

        public ThrownAxe(GameObject _visual)
        {
            Visual = _visual;
        }
    }
}
