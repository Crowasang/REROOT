using UnityEngine;

// 파편이 한 번 휘두를 때 넘기는 나무 한도를 정수로 맞춘다(순수, SplinterMaxHits 스탯).
public static class SplinterLimit
{
    public static int MaxHits(float _evaluated) => Mathf.Max(1, Mathf.RoundToInt(_evaluated));
}
