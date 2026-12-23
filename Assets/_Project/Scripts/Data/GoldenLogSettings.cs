using UnityEngine;

// 황금 통나무 수치. 나올 확률은 씨앗 강화(StatType.GoldenLogChance)가 정한다.
[CreateAssetMenu(fileName = "GoldenLogSettings", menuName = "REROOT/Golden Log Settings")]
public class GoldenLogSettings : ScriptableObject
{
    [Header("보상(서버)")]
    [Tooltip("그 휘두르기로 벤 목재 값의 몇 배를 바로 주는지(가방 목재는 따로 그대로 받는다)")]
    [SerializeField, Min(0f)] private float _goldMultiplier = 10f;

    [Header("날아오는 황금 통나무(내 화면)")]
    [SerializeField] private Material _logMaterial;
    [Tooltip("보통 통나무보다 몇 배 큰지")]
    [SerializeField, Min(0.1f)] private float _logScale = 2f;
    [Tooltip("날아오는 시간(초). 보통보다 길어야 눈에 들어온다.")]
    [SerializeField, Min(0.05f)] private float _flySeconds = 0.8f;

    public float GoldMultiplier => _goldMultiplier;
    public Material LogMaterial => _logMaterial;
    public float LogScale => _logScale;
    public float FlySeconds => _flySeconds;
}
