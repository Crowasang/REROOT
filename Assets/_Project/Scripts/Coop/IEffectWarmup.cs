using UnityEngine;

/// <summary>
/// 처음 쓰는 순간 끊기는 연출. 로딩 화면이 가리는 동안 CoopLoadingReporter가 한 번 그리게 해서
/// 그래픽 준비(셰이더 상태·모델·버퍼)를 미리 끝낸다. 소리·흔들림·판정은 없어야 한다.
/// </summary>
public interface IEffectWarmup
{
    /// <summary>_point는 내 카메라 앞 바닥, _forward는 카메라가 보는 바닥 방향이다.</summary>
    void Warm(Vector3 _point, Vector3 _forward);

    /// <summary>로딩 화면이 열리기 직전. 덮는 시간(CoopLoadingReporter.WARM_SECONDS)보다 오래 남는 연출은 여기서 치운다.</summary>
    void EndWarm() { }
}
