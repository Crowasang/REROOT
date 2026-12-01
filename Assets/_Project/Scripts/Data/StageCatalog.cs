using System.Collections.Generic;
using UnityEngine;

// 게임에 있는 스테이지 목록. 이 순서대로 해금되고 강화 화면에서 고른다.
[CreateAssetMenu(fileName = "StageCatalog", menuName = "REROOT/Stage Catalog")]
public class StageCatalog : ScriptableObject
{
    [SerializeField] private StageData[] _stages;

    public IReadOnlyList<StageData> Stages => _stages;
}
