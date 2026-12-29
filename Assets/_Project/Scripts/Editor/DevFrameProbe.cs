using R3;
using UnityEditor;
using UnityEngine;

// 개발용(에디터 전용): 플레이 중 몇 초 동안 프레임 시간을 재서 평균·가장 긴 프레임을 콘솔에 찍는다(정화의 물결 렉 확인).
public static class DevFrameProbe
{
    private const float SECONDS = 5f;

    [MenuItem("REROOT/Dev/Measure Frames 5s")]
    private static void Measure()
    {
        float _end = Time.realtimeSinceStartup + SECONDS;
        float _worst = 0f;
        float _sum = 0f;
        int _count = 0;
        Observable.EveryUpdate().Skip(1).TakeWhile(_ => Time.realtimeSinceStartup < _end).Subscribe(
            _ =>
            {
                float _ms = Time.unscaledDeltaTime * 1000f;
                _worst = Mathf.Max(_worst, _ms);
                _sum += _ms;
                _count++;
            },
            _ => Debug.Log($"[프레임] {SECONDS}초 {_count}프레임, 평균 {_sum / Mathf.Max(1, _count):F1}ms, 가장 긴 프레임 {_worst:F1}ms"));
    }

    [MenuItem("REROOT/Dev/Measure Frames 5s", true)]
    private static bool IsPlaying() => EditorApplication.isPlaying;
}
