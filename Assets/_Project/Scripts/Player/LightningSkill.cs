using System.Collections.Generic;
using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 환생 영구 강화 "번개". 휘두르기가 맞는 순간 확률로 플레이어 둘레의 가까운 나무 여러 그루에 번개가 떨어진다.
// 번개 피해 = 공격력 × 배율(치명타는 대상마다 따로 굴린다). 확률(LightningChance)이 0이면 아무 일도 하지 않는다.
// 2단계(LightningChains ≥ 1)부터는 맞은 나무마다 옆 나무로 번개가 튀어 같은 피해를 준다.
[RequireComponent(typeof(PlayerAttack))]
public class LightningSkill : MonoBehaviour, IDamageSource
{
    // 옆 나무로 튀는 번개를 나무 몸통 높이에 그린다.
    private const float CHAIN_HEIGHT = 1.6f;

    [Header("번개 줄기")]
    [Tooltip("번개 줄기 머티리얼(Sprites/Default 같은 정점 색을 쓰는 unlit)")]
    [SerializeField] private Material _boltMaterial;
    [SerializeField] private Color _boltColor = new(0.8f, 0.92f, 1f, 1f);
    [Tooltip("번개가 시작되는 높이(맞는 나무 위)")]
    [SerializeField, Min(1f)] private float _boltHeight = 9f;
    [SerializeField, Min(0.01f)] private float _boltWidth = 0.18f;
    [Tooltip("줄기를 몇 마디로 꺾을지")]
    [SerializeField, Range(2, 20)] private int _boltSegments = 9;
    [Tooltip("마디가 옆으로 흔들리는 최대 거리")]
    [SerializeField, Min(0f)] private float _boltJitter = 0.45f;
    [Tooltip("줄기가 보였다 사라지는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _boltLifetime = 0.28f;

    [Header("섬광")]
    [SerializeField] private Color _flashColor = new(0.7f, 0.85f, 1f, 1f);
    [SerializeField, Min(0f)] private float _flashIntensity = 8f;
    [SerializeField, Min(0.5f)] private float _flashRange = 7f;

    private readonly Subject<DamageHit> _onDamageDealt = new();
    private readonly DamageableQuery _query = new();
    private readonly List<IDamageable> _found = new();
    private readonly List<Vector3> _positions = new();
    private readonly List<int> _picked = new();
    private readonly List<int> _struck = new();
    private readonly List<int> _chainHits = new();
    private readonly List<int> _chainFrom = new();
    private ObjectPool<LineRenderer> _boltPool;
    private Light _flash;
    private PlayerStats _stats;

    public Observable<DamageHit> OnDamageDealt => _onDamageDealt;

    [Inject]
    public void Construct(PlayerStats _stats)
    {
        this._stats = _stats;
    }

    private void Awake()
    {
        _boltPool = new ObjectPool<LineRenderer>(CreateBolt, _bolt => _bolt.gameObject.SetActive(true), ReleaseBolt, DestroyBolt);
        _flash = CreateFlash();
    }

    private void Start()
    {
        GetComponent<PlayerAttack>().OnSwingHit.Subscribe(OnSwingHit).AddTo(this);
    }

    private void OnDestroy()
    {
        _boltPool?.Clear();
        _onDamageDealt.Dispose();
    }

    private void OnSwingHit(SwingHit _hit)
    {
        if (_stats == null || Random.value >= _stats.LightningChance.CurrentValue)
        {
            return;
        }

        PlayerStatsData _data = _stats.Data;
        int _chains = _stats.LightningChains.CurrentValue;

        // 튀기기가 있으면 번개 반경 바깥의 옆 나무까지 후보로 모은다(떨어지는 대상은 Pick이 번개 반경 안으로 거른다).
        float _searchRadius = _data.LightningRadius + (_chains > 0 ? _data.LightningChainRadius : 0f);
        _query.Collect(_hit.Origin, _searchRadius, _found);
        _positions.Clear();
        foreach (IDamageable _target in _found)
        {
            _positions.Add(_target is Component _component ? _component.transform.position : _hit.Origin);
        }

        LightningTargets.Pick(_positions, _hit.Origin, _data.LightningRadius, _data.LightningMaxTargets, _picked);
        if (_picked.Count > 0)
        {
            int _damage = Mathf.Max(1, Mathf.RoundToInt(_stats.Damage.CurrentValue * _data.LightningDamageMultiplier));
            foreach (int _index in _picked)
            {
                Strike(_index, _damage);
                ShowBolt(_positions[_index] + Vector3.up * _boltHeight, _positions[_index]);
            }

            Flash(_positions[_picked[0]]);
            Chain(_chains, _damage, _data.LightningChainRadius);
        }

        _found.Clear();
    }

    // 튀기기: 한 번 튈 때마다 지금까지 맞은 나무가 각자 안 맞은 가장 가까운 옆 나무로 번개를 옮긴다.
    private void Chain(int _chains, int _damage, float _radius)
    {
        _struck.Clear();
        _struck.AddRange(_picked);
        for (int _wave = 0; _wave < _chains; _wave++)
        {
            LightningTargets.PickChain(_positions, _struck, _radius, _chainHits, _chainFrom);
            if (_chainHits.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _chainHits.Count; i++)
            {
                Strike(_chainHits[i], _damage);
                ShowBolt(_positions[_chainFrom[i]] + Vector3.up * CHAIN_HEIGHT, _positions[_chainHits[i]] + Vector3.up * CHAIN_HEIGHT * 0.5f);
            }

            _struck.AddRange(_chainHits);
        }
    }

    private void Strike(int _index, int _damage)
    {
        _onDamageDealt.OnNext(PlayerHit.Deal(_found[_index], _damage, _stats.CritChance.CurrentValue, _stats.CritMultiplier, _positions[_index]));
    }

    // 시작점에서 끝점까지 지그재그로 꺾인 줄기를 그리고, 가늘어지며 사라진 뒤 풀로 돌려보낸다.
    // 하늘에서 떨어지는 번개와 옆 나무로 튀는 번개가 같이 쓴다.
    private void ShowBolt(Vector3 _start, Vector3 _end)
    {
        LineRenderer _bolt = _boltPool.Get();
        _bolt.positionCount = _boltSegments + 1;
        for (int i = 0; i <= _boltSegments; i++)
        {
            float _t = (float)i / _boltSegments;
            Vector3 _point = Vector3.Lerp(_start, _end, _t);
            if (i > 0 && i < _boltSegments)
            {
                _point += Random.insideUnitSphere * _boltJitter;
            }

            _bolt.SetPosition(i, _point);
        }

        SetBoltFade(_bolt, 1f);
        DOVirtual.Float(1f, 0f, _boltLifetime, _alpha => SetBoltFade(_bolt, _alpha))
            .SetEase(Ease.InQuad)
            .SetLink(gameObject)
            .OnComplete(() => _boltPool.Release(_bolt));
    }

    private void SetBoltFade(LineRenderer _bolt, float _alpha)
    {
        Color _color = _boltColor;
        _color.a *= _alpha;
        _bolt.startColor = _color;
        _bolt.endColor = _color;
        _bolt.widthMultiplier = _boltWidth * Mathf.Lerp(0.3f, 1f, _alpha);
    }

    private void Flash(Vector3 _ground)
    {
        _flash.transform.position = _ground + Vector3.up * 2f;
        _flash.DOKill();
        _flash.intensity = _flashIntensity;
        _flash.DOIntensity(0f, _boltLifetime * 1.5f).SetLink(gameObject);
    }

    private LineRenderer CreateBolt()
    {
        var _object = new GameObject("LightningBolt");
        var _bolt = _object.AddComponent<LineRenderer>();
        _bolt.sharedMaterial = _boltMaterial;
        _bolt.useWorldSpace = true;
        _bolt.numCapVertices = 2;
        _bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _bolt.receiveShadows = false;
        return _bolt;
    }

    private static void ReleaseBolt(LineRenderer _bolt)
    {
        if (_bolt != null)
        {
            _bolt.gameObject.SetActive(false);
        }
    }

    private static void DestroyBolt(LineRenderer _bolt)
    {
        if (_bolt != null)
        {
            Destroy(_bolt.gameObject);
        }
    }

    // 플레이어를 따라다니지 않도록 부모 없이 만든다(씬이 바뀌면 같이 사라진다).
    private Light CreateFlash()
    {
        var _object = new GameObject("LightningFlash");
        var _light = _object.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.color = _flashColor;
        _light.range = _flashRange;
        _light.intensity = 0f;
        _light.shadows = LightShadows.None;
        return _light;
    }
}
