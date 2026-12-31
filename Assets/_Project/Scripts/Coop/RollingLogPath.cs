using UnityEngine;

// 굴러가는 통나무가 가는 길 계산(순수). 길 자체는 GiantAxeLane(앞으로 뻗은 네모)을 같이 쓴다.
public static class RollingLogPath
{
    /// <summary>숲 한가운데 공터(분쇄기 자리, 원점 중심)에 닿기 전까지 갈 수 있는 거리(m).</summary>
    public static float Reach(Vector3 _start, Vector3 _forward, float _length, float _clearRadius)
    {
        float _toward = _start.x * _forward.x + _start.z * _forward.z;
        // 공터에서 멀어지는 쪽이면 막히지 않는다.
        if (_toward >= 0f)
        {
            return _length;
        }

        float _outside = _start.x * _start.x + _start.z * _start.z - _clearRadius * _clearRadius;
        if (_outside <= 0f)
        {
            return 0f;
        }

        float _discriminant = _toward * _toward - _outside;
        return _discriminant < 0f ? _length : Mathf.Min(_length, -_toward - Mathf.Sqrt(_discriminant));
    }

    /// <summary>마지막 나무를 지나 조금 더 구르고 멈출 거리(m). 빈 땅을 오래 굴러가지 않게 한다.</summary>
    public static float StopAt(float _lastTree, float _length, float _margin)
    {
        return Mathf.Min(_length, _lastTree + _margin);
    }

    /// <summary>미끄러지지 않고 구른 각도(도).</summary>
    public static float Degrees(float _distance, float _radius)
    {
        return _distance / Mathf.Max(0.01f, _radius) * Mathf.Rad2Deg;
    }

    /// <summary>통나무가 길면(길 폭) 굵기도 커진다.</summary>
    public static float LogRadius(float _width, float _share, float _min, float _max)
    {
        return Mathf.Clamp(_width * _share, _min, _max);
    }
}
