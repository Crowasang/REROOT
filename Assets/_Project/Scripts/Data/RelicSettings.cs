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
        [Tooltip("유물 나무 체력 = 그 자리 보통 나무 체력 × 이 값. 멀수록 크게 두어 먼 유물만 먼저 캐기 어렵게 한다.")]
        [SerializeField, Min(1)] private int _hpMultiplier;

        public float Distance => _distance;
        public int Seeds => _seeds;
        public int HpMultiplier => Mathf.Max(1, _hpMultiplier);
    }

    [Tooltip("유물 나무 목록(가까운 것부터). 순서가 유물 번호다.")]
    [SerializeField] private Entry[] _relics = Array.Empty<Entry>();
    [Tooltip("유물 나무가 빛나는 색(HDR, 블룸)")]
    [SerializeField, ColorUsage(true, true)] private Color _glowColor = new(1.6f, 1.4f, 0.5f, 1f);
    [Tooltip("빛기둥 높이(m). 안개 위로 보일 만큼")]
    [SerializeField, Min(1f)] private float _beamHeight = 60f;

    public IReadOnlyList<Entry> Relics => _relics;
    public Color GlowColor => _glowColor;
    public float BeamHeight => _beamHeight;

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
