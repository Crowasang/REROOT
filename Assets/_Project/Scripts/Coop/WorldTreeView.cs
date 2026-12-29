using UnityEngine;
using UnityEngine.Rendering;

// 숲 북쪽 너머의 세계수와 둘레 보라 안개 덩어리(CoopScene의 WorldTree). 자리·크기는 WorldTreePresenter가 정한다.
// 모델은 높이 1m(바닥 중심이 원점)로 들어와 _model 크기 = 높이, 안개 덩어리는 지름 1 구라 _mist 크기 = 반지름 × 2.
// 빛기둥(_beam)은 세계수 가운데의 얇은 보라 빛(원기둥, 안개 셰이더라 위로 옅어짐). 크기 = (반지름 × 2, 높이 × 2, 반지름 × 2): 셰이더가 물체 높이 0.5에서 다 옅어지므로 그 지점이 높이가 된다.
// 다 베기 전에는 짙은 안개 속 보이지 않는 벽(북쪽 벽 가운데)이 막고, 다 베면 안개와 함께 열린다.
// 세계수 땅과 둘레의 보이지 않는 벽(_zone)은 씬에 안개 반지름 150m에 맞춰 놓았다.
public class WorldTreeView : MonoBehaviour
{
    [Tooltip("세계수 모델의 부모(크기 = 높이).")]
    [SerializeField] private Transform _model;

    [Tooltip("보라 안개 덩어리의 부모(크기 = 지름).")]
    [SerializeField] private Transform _mist;

    [Tooltip("빛기둥의 부모(원기둥, 가운데가 땅). 시작 자리에서도 숲 위로 목표가 보이게 높다. 벽·구역과는 상관없다.")]
    [SerializeField] private Transform _beam;

    [Tooltip("북쪽 벽 가운데. 안개 속 보이지 않는 벽으로, 숲을 다 베면 꺼진다.")]
    [SerializeField] private Collider _mistWall;

    [Tooltip("세계수 땅과 둘레의 보이지 않는 벽.")]
    [SerializeField] private Transform _zone;

    // 도끼가 닿은 충돌체를 받는 칸. 세계수 둘레에는 땅·보이지 않는 벽·플레이어뿐이라 이 정도면 넉넉하다.
    private readonly Collider[] _touched = new Collider[16];

    private static readonly int CRACK_ID = Shader.PropertyToID("_WorldTreeCrack");
    private static readonly int CUT_ID = Shader.PropertyToID("_WorldTreeCut");
    private static readonly int OUTLINE_ID = Shader.PropertyToID("_WorldTreeOutline");
    private static readonly int CULL_ID = Shader.PropertyToID("_Cull");
    private static readonly int FOG_SCALE_ID = Shader.PropertyToID("_PurifyFogScale");

    // 세계수 모델이 쓰는 정화 복제본(WorldTreePresenter가 넣는다). 세계수만 써서 값을 바꿔도 숲에 번지지 않는다.
    private Material[] _materials = System.Array.Empty<Material>();
    // 쓰러질 때 남는 밑동(WorldTreePresenter가 만든다). 평소에는 땅속 멀리 둔다: 렌더러를 켜고 끄면 숲 목록을 통째로 다시 만든다.
    private Transform _stump;
    private Material[] _stumpMaterials = System.Array.Empty<Material>();
    private Vector3 _home;
    private float _glow;

    public Vector3 Position => transform.position;
    /// <summary>금이 뻗은 정도(0~1).</summary>
    public float Crack { get; private set; }
    public Transform ModelRoot => _model;
    public Transform MistRoot => _mist;
    public Transform BeamRoot => _beam;
    public Transform ZoneRoot => _zone;
    public Renderer[] ModelRenderers => _model.GetComponentsInChildren<Renderer>(true);
    public Renderer[] MistRenderers => _mist.GetComponentsInChildren<Renderer>(true);
    public Renderer[] BeamRenderers => _beam != null ? _beam.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();

    /// <summary>세계수를 자리에 세우고 높이·안개 반지름에 맞춘다. 모델은 뿌리가 땅에 닿게 묻는다(부딪힘은 모델 모양 그대로 MeshCollider).</summary>
    public void Place(Vector3 _position, float _height, float _mistRadius, float _sinkDepth)
    {
        transform.position = _position;
        _model.localScale = Vector3.one * _height;
        _home = Vector3.down * _sinkDepth;
        _model.localPosition = _home;
        _mist.localScale = Vector3.one * (_mistRadius * 2f);
    }

    /// <summary>빛기둥 크기(반지름·사라지는 높이).</summary>
    public void PlaceBeam(float _radius, float _height)
    {
        if (_beam != null)
        {
            _beam.localScale = new Vector3(_radius * 2f, _height * 2f, _radius * 2f);
        }
    }

    /// <summary>줄기를 꺾어 _direction(수평, 길이 1) 쪽으로 _degrees만큼 기울인다. 밑동과 뿌리는 남는다. 0이면 똑바로 선 온전한 나무.</summary>
    public void SetFall(Vector3 _direction, float _degrees, WorldTreeSettings _settings)
    {
        bool _isBroken = _degrees > 0f;
        Quaternion _tilt = WorldTreeFallStage.Tilt(_direction, _degrees);
        Vector3 _hinge = WorldTreeFallStage.Hinge(_direction, _settings);
        _model.localRotation = _tilt;
        _model.localPosition = _hinge + _tilt * (_home - _hinge);
        SetCut(_materials, _isBroken ? -1f : 0f);
        if (_stump == null)
        {
            return;
        }

        SetCut(_stumpMaterials, 1f);
        _stump.localScale = _model.localScale;
        _stump.SetPositionAndRotation(_isBroken ? transform.position + _home : ForestRendererPool.PARKED, Quaternion.identity);
    }

    /// <summary>쓰러질 때 남는 밑동. 만들자마자 땅속 멀리 둔다.</summary>
    public void SetStump(Transform _stump, Material[] _stumpMaterials)
    {
        this._stump = _stump;
        this._stumpMaterials = _stumpMaterials;
        _stump.position = ForestRendererPool.PARKED;
        ApplyCrack();
    }

    // 1 = 밑동만, -1 = 꺾인 줄기만, 0 = 전부. 꺾인 속이 보이게 뒷면도 그린다.
    private static void SetCut(Material[] _materials, float _side)
    {
        foreach (Material _material in _materials)
        {
            Vector4 _cut = _material.GetVector(CUT_ID);
            _cut.x = _side;
            _material.SetVector(CUT_ID, _cut);
            _material.SetFloat(CULL_ID, (float)(_side == 0f ? CullMode.Back : CullMode.Off));
        }
    }

    /// <summary>금·안개 값을 넣을 세계수 재질들.</summary>
    public void SetMaterials(Material[] _materials)
    {
        this._materials = _materials;
        ApplyCrack();
    }

    /// <summary>금이 밑동에서 위로 뻗은 정도(0 = 없음, 1 = 다 뻗음).</summary>
    public void SetCrack(float _amount)
    {
        Crack = _amount;
        ApplyCrack();
    }

    /// <summary>금이 하얗게 밝아진 정도(0 = 보라, 1 = 하양).</summary>
    public void SetCrackGlow(float _amount)
    {
        _glow = _amount;
        ApplyCrack();
    }

    /// <summary>벨 수 있을 때 뿌리와 땅의 경계를 빛나는 선으로 그릴지. 선은 가까이 가야 보인다(거리는 WorldTreeSettings).</summary>
    public void SetOutlined(bool _isOutlined)
    {
        foreach (Material _material in _materials)
        {
            Vector4 _outline = _material.GetVector(OUTLINE_ID);
            _outline.w = _isOutlined ? 1f : 0f;
            _material.SetVector(OUTLINE_ID, _outline);
        }
    }

    /// <summary>안개를 받는 정도(1 = 숲 나무만큼).</summary>
    public void SetFogScale(float _scale)
    {
        foreach (Material _material in _materials)
        {
            _material.SetFloat(FOG_SCALE_ID, _scale);
        }

        foreach (Material _material in _stumpMaterials)
        {
            _material.SetFloat(FOG_SCALE_ID, _scale);
        }
    }

    private void ApplyCrack()
    {
        foreach (Material _material in _stumpMaterials)
        {
            _material.SetVector(CRACK_ID, new Vector4(Crack, _glow, 0f, 0f));
        }

        foreach (Material _material in _materials)
        {
            _material.SetVector(CRACK_ID, new Vector4(Crack, _glow, 0f, 0f));
        }
    }

    /// <summary>세계수 모델을 보이거나 치운다(부딪힘과 남은 밑동도 함께).</summary>
    public void SetModelVisible(bool _isVisible)
    {
        _model.gameObject.SetActive(_isVisible);
        if (!_isVisible && _stump != null)
        {
            _stump.position = ForestRendererPool.PARKED;
        }
    }

    /// <summary>도끼가 지나간 자리(_from에서 _to까지, 굵기 _radius)가 세계수 몸통이나 뿌리에 닿았는지. 모델 모양 그대로 보므로 둘레 어디서 쳐도 된다.</summary>
    public bool IsHitBy(Vector3 _from, Vector3 _to, float _radius)
    {
        int _count = Physics.OverlapCapsuleNonAlloc(_from, _to, _radius, _touched, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < _count; i++)
        {
            if (_touched[i].transform.IsChildOf(_model))
            {
                return true;
            }
        }

        return false;
    }

    public void SetMistVisible(bool _isVisible)
    {
        foreach (Renderer _renderer in MistRenderers)
        {
            _renderer.enabled = _isVisible;
        }

        foreach (Renderer _renderer in BeamRenderers)
        {
            _renderer.enabled = _isVisible;
        }
    }

    /// <summary>안개 속 보이지 않는 벽을 연다(숲을 다 벤 뒤).</summary>
    public void SetPassable(bool _isPassable)
    {
        if (_mistWall != null)
        {
            _mistWall.enabled = !_isPassable;
        }
    }
}
