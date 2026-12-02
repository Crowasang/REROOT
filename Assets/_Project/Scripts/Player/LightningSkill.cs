using System.Collections.Generic;
using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 환생 영구 강화 "번개". 휘두르기가 맞는 순간 확률로 플레이어 둘레의 가까운 나무 여러 그루에 번개가 떨어진다.
// 번개 피해 = 공격력 × 배율(치명타는 대상마다 따로 굴린다). 확률(LightningChance)이 0이면 아무 일도 하지 않는다.
[RequireComponent(typeof(PlayerAttack))]
public class LightningSkill : MonoBehaviour, IDamageSource
{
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
        _query.Collect(_hit.Origin, _data.LightningRadius, _found);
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
                Vector3 _ground = _positions[_index];
                _onDamageDealt.OnNext(PlayerHit.Deal(_found[_index], _damage, _stats.CritChance.CurrentValue, _stats.CritMultiplier, _ground));
                ShowBolt(_ground);
            }

            Flash(_positions[_picked[0]]);
        }

        _found.Clear();
    }

    // 하늘에서 바닥까지 지그재그로 꺾인 줄기를 그리고, 가늘어지며 사라진 뒤 풀로 돌려보낸다.
    private void ShowBolt(Vector3 _ground)
    {
        LineRenderer _bolt = _boltPool.Get();
        _bolt.positionCount = _boltSegments + 1;
        for (int i = 0; i <= _boltSegments; i++)
        {
            float _t = (float)i / _boltSegments;
            Vector3 _point = _ground + Vector3.up * (_boltHeight * (1f - _t));
            if (i > 0 && i < _boltSegments)
            {
                Vector2 _offset = Random.insideUnitCircle * _boltJitter;
                _point += new Vector3(_offset.x, 0f, _offset.y);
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
