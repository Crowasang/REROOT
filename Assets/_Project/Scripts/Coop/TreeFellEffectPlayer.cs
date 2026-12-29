using R3;
using UnityEngine;
using VContainer;

// 나무가 쓰러지는 타격을 받으면 나무를 튀겨 올리고(TreePopRenderer) 그 자리에 먼지·부스러기 파티클을, 안 쓰러지면 나무 조각을, 치명타면 금빛 불꽃을 재생한다.
// IForest.OnTreeHit은 호스트·참가자 모두에게 오므로 모든 화면에서 재생된다. 연출 없는 스냅샷은 이벤트가 없어 재생되지 않는다.
// 파티클은 종류마다 하나를 자리만 옮기며 뿌린다(ParticleBurst).
public class TreeFellEffectPlayer : MonoBehaviour, IEffectWarmup
{
    [SerializeField] private TreeFellEffect _effect;

    private IForest _forest;
    private ForestModels _models;
    private ILocalPlayer _localPlayer;
    private ForestRenderSettings _render;
    private TreePopRenderer _pops;
    private ParticleBurst _dust;
    private ParticleBurst _debris;
    private ParticleBurst _chips;
    private ParticleBurst _crit;

    // 치명타 불꽃·나무 조각을 띄우는 높이(밑동에서, 도끼가 닿는 몸통 높이)
    private const float HIT_HEIGHT = 1.2f;
    // 쓰러지지 않은 타격에 튀는 나무 조각의 크기
    private const float CHIP_SCALE = 0.8f;

    [Inject]
    public void Construct(IForest _forest, ForestModels _models, ILocalPlayer _localPlayer, ForestRenderSettings _render, CoopSettings _settings)
    {
        this._forest = _forest;
        this._models = _models;
        this._localPlayer = _localPlayer;
        this._render = _render;
        if (_effect == null)
        {
            Debug.LogWarning("TreeFellEffectPlayer: _effect가 비어 있어 나무 쓰러짐 파티클을 재생하지 않습니다.", this);
            return;
        }

        // 먼지·부스러기는 나무 크기에 맞춘다.
        _dust = Create(_effect.DustPrefab, _settings.TreeBaseScale);
        _debris = Create(_effect.DebrisPrefab, _settings.TreeBaseScale);
        _chips = Create(_effect.DebrisPrefab, CHIP_SCALE);
        _crit = Create(_effect.CritSparkPrefab, 1f);
        _pops = new TreePopRenderer(_effect, gameObject.layer);
        Observable.EveryUpdate().Subscribe(_ => _pops.Draw(Time.time, ViewerPosition)).AddTo(this);

        _forest.OnTreeHit.Subscribe(Play).AddTo(this);
    }

    /// <summary>나무 튀기기와 파티클을 한 번씩 그려 둔다(로딩 화면 뒤).</summary>
    public void Warm(Vector3 _point, Vector3 _forward)
    {
        if (_pops == null || _forest.Stage == null)
        {
            return;
        }

        TreePlacement _placement = new(_point, 0f, 1f, false);
        _pops.Add(_models.Get(_forest.DataFor(_placement)), _placement, _forward, Time.time);
        _pops.Prepare(_models.Get(_forest.DataFor(_placement.AsRelic())));
        _dust?.Play(_point);
        _debris?.Play(_point);
        _chips?.Play(_point);
        _crit?.Play(_point);
    }

    private Vector3 ViewerPosition
    {
        get
        {
            Component _viewer = _localPlayer.Player.CurrentValue;
            return _viewer != null ? _viewer.transform.position : transform.position;
        }
    }

    private void OnDestroy()
    {
        _pops?.Dispose();
    }

    private ParticleBurst Create(ParticleSystem _prefab, float _scale)
    {
        return _prefab != null ? new ParticleBurst(_prefab, transform, _scale, _effect.MaxBursts) : null;
    }

    private void Play(ForestHit _hit)
    {
        Vector3 _away = _hit.Position - ViewerPosition;
        _away.y = 0f;
        if (_away.sqrMagnitude > _render.ViewDistance * _render.ViewDistance)
        {
            return;
        }

        Vector3 _trunk = _hit.Position + Vector3.up * HIT_HEIGHT;
        if (_hit.IsCritical)
        {
            _crit?.Play(_trunk);
        }

        if (!_hit.IsFelled)
        {
            _chips?.Play(_trunk);
            return;
        }

        TreePlacement _placement = _forest.PlacementOf(_hit.Index);
        // 누가 벴는지는 화면마다 오지 않으므로 내 쪽에서 멀어지게 튄다(내 시야를 가리지 않는다).
        _pops.Add(_models.Get(_forest.DataFor(_placement)), _placement, _away.sqrMagnitude > 1e-4f ? _away.normalized : Vector3.forward, Time.time);
        _dust?.Play(_hit.Position);
        _debris?.Play(_hit.Position);
    }
}
