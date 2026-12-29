using UnityEngine;

// 도끼 단계 스탯 값을 손에 들 도끼 모델 번호로 바꾼다. 모델이 모자라면 마지막 모델을 쓴다.
public static class AxeTierMath
{
    public static int ToIndex(float _statValue, int _tierCount)
    {
        if (_tierCount <= 0)
        {
            return 0;
        }

        return Mathf.Clamp(Mathf.FloorToInt(_statValue), 0, _tierCount - 1);
    }
}
