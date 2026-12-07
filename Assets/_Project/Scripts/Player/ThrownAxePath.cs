using UnityEngine;

// 날린 도끼의 길. t 0~0.5는 시작점 → 앞쪽 끝(점점 느려짐), 0.5~1은 앞쪽 끝 → 돌아올 자리(점점 빨라짐).
// 돌아올 자리는 매 프레임 플레이어 위치를 넣어서, 움직이는 플레이어에게 돌아오게 한다.
public static class ThrownAxePath
{
    public static Vector3 Position(Vector3 _start, Vector3 _far, Vector3 _returnPoint, float _t)
    {
        _t = Mathf.Clamp01(_t);
        if (!IsReturning(_t))
        {
            float _out = _t * 2f;
            return Vector3.LerpUnclamped(_start, _far, 1f - (1f - _out) * (1f - _out));
        }

        float _back = (_t - 0.5f) * 2f;
        return Vector3.LerpUnclamped(_far, _returnPoint, _back * _back);
    }

    public static bool IsReturning(float _t) => _t > 0.5f;
}
