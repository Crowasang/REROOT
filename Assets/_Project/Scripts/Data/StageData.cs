using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 스테이지 하나: 숲에 깔 나무 2종. 가운데(플레이어 시작 자리)는 첫 번째 나무, 바깥 테두리 구역은 두 번째 나무.
[CreateAssetMenu(fileName = "Stage", menuName = "REROOT/Stage Data")]
public class StageData : ScriptableObject
{
    // 오염 나무 한 단계: 숲 가운데서 이 거리부터 이 나무가 선다.
    [Serializable]
    private struct CorruptedTree
    {
        [Tooltip("숲 가운데서 이 거리(m)부터 이 나무로 바뀐다. 가까운 것부터 적는다.")]
        public float StartDistance;
        [Tooltip("생김새만 쓴다. 체력·보상은 그 자리 숲 나무 값(거리 배율 포함) 그대로다.")]
        public TreeData Tree;
    }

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

    [Header("오염 나무")]
    [Tooltip("멀수록 더 오염된 나무(가까운 단계부터). 비우면 어디서나 위 나무 2종만 선다.")]
    [SerializeField] private CorruptedTree[] _corruptedTrees = Array.Empty<CorruptedTree>();
    [Tooltip("단계 경계 앞뒤로 두 종류가 섞이는 거리(m)")]
    [SerializeField, Min(0f)] private float _corruptedBlend = 25f;

    private float[] _corruptedStarts;

    public int StageNumber => _stageNumber;
    public string StageName => _stageName;
    public UpgradeData UnlockUpgrade => _unlockUpgrade;
    public TreeData PrimaryTree => _primaryTree;
    public TreeData SecondaryTree => _secondaryTree;
    public float SecondaryRatio => _secondaryTree != null ? _secondaryRatio : 0f;
    public float BorderWobble => _borderWobble;
    public float CorruptedBlend => _corruptedBlend;
    public int CorruptedCount => _corruptedTrees.Length;
    /// <summary>오염 단계마다 시작하는 거리. 나무마다 물으므로 한 번만 만든다.</summary>
    public IReadOnlyList<float> CorruptedStarts => _corruptedStarts ??= _corruptedTrees.Select(_entry => _entry.StartDistance).ToArray();

    /// <summary>오염 단계(1부터)의 나무. 단계가 0이거나 나무가 비었으면 null.</summary>
    public TreeData CorruptedTreeAt(int _corruption)
    {
        return _corruption >= 1 && _corruption <= _corruptedTrees.Length ? _corruptedTrees[_corruption - 1].Tree : null;
    }

    // 인스펙터에서 거리를 바꾸면 다시 만든다.
    private void OnValidate()
    {
        _corruptedStarts = null;
    }
}
