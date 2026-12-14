using System.Collections.Generic;
using UnityEngine;

// 엔딩 심기 연출의 계산(네트워크·씬 없이 시험할 수 있게 뺐다). 시간표는 EndingTimeline, 자리는 EndingStage.
public static class EndingCinematicMath
{
    // 싹이 튀어나올 때 살짝 커졌다 돌아오는 정도(Back 감속)
    private const float SPROUT_OVERSHOOT = 1.70158f;

    /// <summary>검은 판 진하기(0 = 안 보임, 1 = 새까맘). 어두워짐 → 까만 동안 → 밝아짐, 그 뒤는 0.</summary>
    public static float FadeAlpha(EndingPhase _phase, float _progress)
    {
        switch (_phase)
        {
            case EndingPhase.FadeOut:
                return Mathf.Clamp01(_progress);
            case EndingPhase.Black:
                return 1f;
            case EndingPhase.FadeIn:
                return 1f - Mathf.Clamp01(_progress);
            default:
                return 0f;
        }
    }

    /// <summary>싹 크기(0 → 1). 끝 근처에서 살짝 넘쳤다가 1로 돌아온다(톡 튀어나오는 느낌).</summary>
    public static float SproutScale(float _progress)
    {
        float _t = Mathf.Clamp01(_progress) - 1f;
        return 1f + (SPROUT_OVERSHOOT + 1f) * _t * _t * _t + SPROUT_OVERSHOOT * _t * _t;
    }

    /// <summary>초록 물결 반지름(m). 처음엔 천천히 퍼져 화면에 보이는 가까운 숲(150m 안)을 지나는 모습이 보이고,
    /// 뒤로 갈수록 빨라져 숲 끝·세계수까지 닿는다.</summary>
    public static float RingRadius(float _progress, float _endRadius)
    {
        float _t = Mathf.Clamp01(_progress);
        return _t * _t * _endRadius;
    }

    /// <summary>지켜보는 사람 자리 번호: 심는 사람을 뺀 플레이어 번호(클라이언트 id) 순서에서 내 순위. 없으면 0.
    /// 모든 컴퓨터가 같은 목록으로 같은 번호를 얻는다.</summary>
    public static int WatcherIndex(ulong _me, ulong _planter, IReadOnlyList<ulong> _players)
    {
        int _rank = 0;
        bool _isListed = false;
        foreach (ulong _id in _players)
        {
            if (_id == _planter)
            {
                continue;
            }

            if (_id == _me)
            {
                _isListed = true;
            }
            else if (_id < _me)
            {
                _rank++;
            }
        }

        return _isListed ? _rank : 0;
    }
}
