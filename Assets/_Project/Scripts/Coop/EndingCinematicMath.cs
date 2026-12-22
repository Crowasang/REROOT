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

    /// <summary>화면 검은 판 진하기. 까만 동안이 끝나기 전에 연출을 맞은 화면(_arrival <= Black)은 암전을 따르고,
    /// 그 뒤에 들어온 사람은 암전 없이 바로 본다. 자리 잡기와 상관없이 정해서 까만 동안 첫 프레임에 밝게 번쩍이지 않는다.</summary>
    public static float ScreenAlpha(EndingPhase _arrival, EndingPhase _phase, float _progress)
    {
        return _arrival <= EndingPhase.Black ? FadeAlpha(_phase, _progress) : 0f;
    }

    /// <summary>세계수가 쓰러진 정도(0 = 서 있음, 1 = 다 넘어감). 화면이 어두워지는 동안 점점 빠르게 넘어간다.</summary>
    public static float WorldTreeFall(EndingPhase _phase, float _progress)
    {
        if (_phase != EndingPhase.FadeOut)
        {
            return 1f;
        }

        float _t = Mathf.Clamp01(_progress);
        return _t * _t;
    }

    /// <summary>세계수를 치웠는지. 화면이 까매진 뒤부터 없다(밝아지면 이미 사라져 있다).</summary>
    public static bool IsWorldTreeGone(EndingPhase _phase)
    {
        return _phase >= EndingPhase.Black;
    }

    /// <summary>씨앗 위치: 심기 전에는 심는 사람 오른손, 심은 뒤나 손이 없으면(심는 사람이 나감, 몸 아바타 없음) 심는 자리.</summary>
    public static Vector3 SeedPoint(bool _isPlanted, Transform _hand, Vector3 _spot)
    {
        return _isPlanted || _hand == null ? _spot : _hand.position;
    }

    /// <summary>싹 크기(0 → 1). 끝 근처에서 살짝 넘쳤다가 1로 돌아온다(톡 튀어나오는 느낌).</summary>
    /// <summary>연출이 _target 단계의 _moment(0~1) 시점에 이르렀는지(그 뒤 단계면 언제나 참)</summary>
    public static bool HasReached(EndingPhase _phase, float _progress, EndingPhase _target, float _moment)
    {
        return _phase > _target || (_phase == _target && _progress >= _moment);
    }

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
