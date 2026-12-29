using System;
using System.Collections.Generic;
using UnityEngine;

// 유물 나무 수치. 숲 시드와 이 값만으로 모든 컴퓨터가 같은 유물 자리를 계산한다(RelicLayout).
// 유물 씨앗 합(TotalSeeds)은 씨앗 강화 전부의 값과 딱 맞아야 한다(테스트로 묶음).
[CreateAssetMenu(fileName = "RelicSettings", menuName = "REROOT/Relic Settings")]
public class RelicSettings : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        [Tooltip("분쇄기(숲 가운데)에서의 거리(m)")]
        [SerializeField, Min(0f)] private float _distance;
        [Tooltip("이 유물을 찾으면 팀이 받는 씨앗")]
        [SerializeField, Min(0)] private int _seeds;
        [Tooltip("유물 나무 체력 = 유물 나무의 기본 체력 × 거리 배율 × 이 값. 그 유물을 만날 무렵 공격력으로 3대쯤 치면 쓰러지게 둔다.")]
        [SerializeField, Min(1)] private int _hpMultiplier;

        public float Distance => _distance;
        public int Seeds => _seeds;
        public int HpMultiplier => Mathf.Max(1, _hpMultiplier);
    }

    [Tooltip("유물 나무 목록(가까운 것부터). 순서가 유물 번호다.")]
    [SerializeField] private Entry[] _relics = Array.Empty<Entry>();
    [Tooltip("유물 자리에 서는 나무(모델과 체력을 쓴다. 보상은 그 자리 숲 나무 기준). 숲 나무와 크기가 비슷해 가까이 가야 다른 나무인 게 보인다.")]
    [SerializeField] private TreeData _tree;

    public IReadOnlyList<Entry> Relics => _relics;
    public TreeData Tree => _tree;

    public int TotalSeeds
    {
        get
        {
            int _total = 0;
            foreach (Entry _entry in _relics)
            {
                _total += _entry.Seeds;
            }

            return _total;
        }
    }
}
