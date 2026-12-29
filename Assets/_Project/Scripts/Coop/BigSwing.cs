using UnityEngine;

// 크게 베기(순수). 휘두를 때마다 한 번 굴려서 뜨면 베는 넓이가 배율만큼 커진다. 그래서 반지름에는 배율의 제곱근을 곱한다.
// 숲 나무는 한 방이라 치명타 피해 대신 쓴다. 확률은 CritChance, 넓이 배율은 CritMultiplier 스탯이다.
public static class BigSwing
{
    public static float Radius(float _radius, float _areaMultiplier, bool _isBig)
    {
        return _isBig ? _radius * Mathf.Sqrt(Mathf.Max(1f, _areaMultiplier)) : _radius;
    }
}
