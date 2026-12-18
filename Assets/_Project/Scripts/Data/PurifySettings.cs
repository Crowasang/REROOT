using System.Collections.Generic;
using UnityEngine;

// 숲 정화 수치. 분쇄기(숲 가운데)에서 멀수록 짙은 보라, 벤 비율만큼 조금씩 연두로 돌아온다.
[CreateAssetMenu(fileName = "PurifySettings", menuName = "REROOT/Purify Settings")]
public class PurifySettings : ScriptableObject
{
    [Tooltip("정화 셰이더(REROOT/Purify). 이름 찾기(Shader.Find)는 빌드에서 셰이더가 빠지므로 에셋으로 들고 있는다.")]
    [SerializeField] private Shader _shader;
    [Tooltip("빌드에 셰이더 변형을 남기는 대리 재질. 숲 재질(나무·소품·바닥)이 쓰는 키워드 조합마다 하나(REROOT/Coop/Build Purify Variants).")]
    [SerializeField] private List<Material> _variantMaterials = new();

    [Tooltip("오염된 색(보라). 원래 색의 밝기에 곱해 물들인다.")]
    [SerializeField] private Color _corruptColor = new(0.52f, 0.32f, 0.68f);
    [Tooltip("숲 가운데의 오염 정도(0~1). 가운데는 연두에 보라가 살짝.")]
    [SerializeField, Range(0f, 1f)] private float _nearCorruption = 0.45f;
    [Tooltip("이 거리(m)부터 오염이 가장 짙다.")]
    [SerializeField, Min(1f)] private float _farDistance = 1250f;
    [Tooltip("나무를 다 베었을 때의 정화 정도(0~1). 나머지는 엔딩 연출이 정화한다.")]
    [SerializeField, Range(0f, 1f)] private float _maxPurity = 0.35f;
    [Tooltip("엔딩 초록 원 가장자리가 부드럽게 바뀌는 너비(m)")]
    [SerializeField, Min(0.1f)] private float _ringEdge = 30f;
    [Tooltip("정화가 하나도 안 됐을 때의 안개색(보라빛)")]
    [SerializeField] private Color _corruptFogColor = new(0.42f, 0.33f, 0.52f);
    [Tooltip("오염된 하늘 색(Skybox/Procedural의 _SkyTint). 안개와 같은 정도로 맑은 하늘(씬 하늘 재질 값)로 돌아간다.")]
    [SerializeField] private Color _corruptSkyTint = new(0.66f, 0.46f, 0.66f);
    [Tooltip("오염된 하늘 아래쪽(지평선 밑) 색(_GroundColor).")]
    [SerializeField] private Color _corruptSkyGround = new(0.28f, 0.22f, 0.32f);
    [Tooltip("오염된 하늘 밝기(_Exposure). 낮을수록 탁하고 어둡다.")]
    [SerializeField, Min(0f)] private float _corruptSkyExposure = 0.55f;
    [Tooltip("오염된 하늘 대기 두께(_AtmosphereThickness). 1.3을 넘으면 지평선이 노래진다.")]
    [SerializeField, Min(0f)] private float _corruptSkyThickness = 1f;
    [Tooltip("바닥 오염 세기 배율. 바닥은 넓고 색이 단조로워 같은 비율이면 티가 덜 나서 더 진하게 물들인다(1 = 나무와 같게).")]
    [SerializeField, Min(0f)] private float _floorStrength = 1.8f;

    public Shader Shader => _shader;
    public IReadOnlyList<Material> VariantMaterials => _variantMaterials;
    public Color CorruptColor => _corruptColor;
    public float NearCorruption => _nearCorruption;
    public float FarDistance => _farDistance;
    public float MaxPurity => _maxPurity;
    public float RingEdge => _ringEdge;
    public Color CorruptFogColor => _corruptFogColor;
    public Color CorruptSkyTint => _corruptSkyTint;
    public Color CorruptSkyGround => _corruptSkyGround;
    public float CorruptSkyExposure => _corruptSkyExposure;
    public float CorruptSkyThickness => _corruptSkyThickness;
    public float FloorStrength => _floorStrength;
}
