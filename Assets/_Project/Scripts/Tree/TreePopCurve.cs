using UnityEngine;

/// <summary>베인 나무가 튀어 오르는 연출의 순수 계산. 진행률(0~1)을 떠오른 높이·밀려난 거리·돌아간 각도·크기로 바꾼다.</summary>
public static class TreePopCurve
{
    /// <summary>어느 한 순간의 모습. 높이·거리·각도는 1이 최대인 비율이다.</summary>
    public readonly struct Pose
    {
        public readonly float Height;
        public readonly float Forward;
        public readonly float Spin;
        public readonly Vector3 Scale;

        public Pose(float _height, float _forward, float _spin, Vector3 _scale)
        {
            Height = _height;
            Forward = _forward;
            Spin = _spin;
            Scale = _scale;
        }
    }

    // 튀는 순간 위로 늘어났다가 제 모습으로 돌아오는 앞부분 비율
    private const float STRETCH_END = 0.25f;

    /// <summary>
    /// 맞는 순간 바로 솟구쳐 가운데서 가장 높고 다시 떨어진다. 앞부분은 _stretch만큼 길쭉하게 늘어나고,
    /// _shrinkStart부터는 점점 작아져 끝에서 0이 된다(땅에 닿기 전에 사라진다).
    /// </summary>
    public static Pose Evaluate(float _t, float _stretch, float _shrinkStart)
    {
        _t = Mathf.Clamp01(_t);
        float _pull = _stretch * (1f - Mathf.Clamp01(_t / STRETCH_END));
        float _late = Mathf.InverseLerp(Mathf.Min(_shrinkStart, 0.99f), 1f, _t);
        float _size = 1f - _late * _late;
        Vector3 _scale = new Vector3(1f - _pull * 0.5f, 1f + _pull, 1f - _pull * 0.5f) * _size;
        return new Pose(4f * _t * (1f - _t), _t, _t, _scale);
    }
}
