using UnityEngine;

// 스테이지 하나: 숲에 깔 나무 2종. 가운데(플레이어 시작 자리)는 첫 번째 나무, 바깥 테두리 구역은 두 번째 나무.
[CreateAssetMenu(fileName = "Stage", menuName = "REROOT/Stage Data")]
public class StageData : ScriptableObject
{
    [SerializeField] private int _stageNumber = 1;
    [Tooltip("게임 화면에 나오는 이름(영어)")]
    [SerializeField] private string _stageName;
    [Tooltip("사면 이 스테이지가 열리는 강화. 비우면 처음부터 열려 있다.")]
    [SerializeField] private UpgradeData _unlockUpgrade;
    [Tooltip("숲의 대부분을 채우는 나무")]
    [SerializeField] private TreeData _primaryTree;
    [Tooltip("맵 바깥 테두리 구역에 나오는 두 번째 나무. 비우면 첫 번째 나무만 깐다.")]
    [SerializeField] private TreeData _secondaryTree;
    [Tooltip("두 번째 나무가 차지하는 바깥 구역 넓이 비율(0~1). 0.3이면 맵 넓이의 30%가 바깥 테두리 구역이다.")]
    [SerializeField, Range(0f, 1f)] private float _secondaryRatio = 0.3f;
    [Tooltip("두 구역 경계가 구불거리는 정도(m). 0이면 반듯한 네모 경계.")]
    [SerializeField, Min(0f)] private float _borderWobble = 2f;

    public int StageNumber => _stageNumber;
    public string StageName => _stageName;
    public UpgradeData UnlockUpgrade => _unlockUpgrade;
    public TreeData PrimaryTree => _primaryTree;
    public TreeData SecondaryTree => _secondaryTree;
    public float SecondaryRatio => _secondaryTree != null ? _secondaryRatio : 0f;
    public float BorderWobble => _borderWobble;
}
