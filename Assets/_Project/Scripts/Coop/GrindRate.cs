using UnityEngine;

// 분쇄기 기본 속도(순수 계산). 혼자일 때 값에서 인원이 한 명 늘 때마다 그 몫만큼 더한다.
public static class GrindRate
{
    /// <summary>1초에 가는 목재 수(강화 배율 전). 인원이 0이면 1명으로 본다.</summary>
    public static float BasePerSecond(float _perPlayer, int _players, float _extraPlayerShare)
    {
        int _count = Mathf.Max(1, _players);
        return Mathf.Max(0f, _perPlayer) * (1f + Mathf.Max(0f, _extraPlayerShare) * (_count - 1));
    }
}
