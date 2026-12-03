using UnityEngine;

/// <summary>무너짐 연출의 순수 계산. 진행률(0~1)을 크기·기울기·흔들림으로 바꾼다. 위치(높이)는 다루지 않는다.</summary>
public static class CrumbleCurve
{
    /// <summary>어느 한 순간의 모습</summary>
    public readonly struct Pose
    {
        public readonly Vector3 Scale;
        public readonly float TiltDegrees;

        public Pose(Vector3 _scale, float _tiltDegrees)
        {
            Scale = _scale;
            TiltDegrees = _tiltDegrees;
        }
    }

    /// <summary>
    /// 진행률 _t(0~1)에서의 크기와 기울기. 앞 _wobbleRatio만큼은 크기 1로 휘청거리기만 하고,
    /// 이후 세로는 빠르게 줄고(납작해짐) 가로는 살짝 커졌다가 끝에서 0이 된다.
    /// </summary>
    public static Pose Evaluate(float _t, float _wobbleRatio, float _widthGrowth, float _tiltDegrees)
    {
        _t = Mathf.Clamp01(_t);
        _wobbleRatio = Mathf.Clamp(_wobbleRatio, 0f, 0.95f);
        float _u = Mathf.Clamp01((_t - _wobbleRatio) / (1f - _wobbleRatio));

        float _height = (1f - _u) * (1f - _u);
        float _width = (1f + _widthGrowth * _u) * (1f - _u * _u * _u);
        return new Pose(new Vector3(_width, _height, _width), _tiltDegrees * _u);
    }

    /// <summary>휘청거리는 동안의 좌우 흔들림 거리(바닥과 나란한 방향). 흔들림이 끝나면 0이다.</summary>
    public static float WobbleOffset(float _t, float _wobbleRatio, float _strength)
    {
        _wobbleRatio = Mathf.Clamp(_wobbleRatio, 0f, 0.95f);
        if (_wobbleRatio <= 0f || _t >= _wobbleRatio)
        {
            return 0f;
        }

        float _p = Mathf.Clamp01(_t / _wobbleRatio);
        return Mathf.Sin(_p * Mathf.PI * 4f) * _strength * (1f - _p);
    }
}
