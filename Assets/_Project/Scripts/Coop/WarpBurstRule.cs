using UnityEngine;

// 목재 순간이동 반짝임을 이 화면에 터뜨릴지(순수).
public static class WarpBurstRule
{
    /// <summary>보는 카메라에서 _minDistance 이상 떨어진 자리만 터뜨린다. 1인칭 내 몸 자리에서 터지면 파티클이 눈앞에 네모로 크게 보인다.</summary>
    public static bool IsVisible(Vector3 _position, Vector3 _viewer, float _minDistance)
    {
        return (_position - _viewer).sqrMagnitude >= _minDistance * _minDistance;
    }
}
