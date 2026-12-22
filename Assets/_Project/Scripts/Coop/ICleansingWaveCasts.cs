using R3;
using UnityEngine;

// 정화의 물결이 퍼지기 시작하는 순간과 그 중심(모든 화면). 소리가 구독한다.
public interface ICleansingWaveCasts
{
    Observable<Vector3> OnCast { get; }
}
