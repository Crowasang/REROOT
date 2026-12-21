using UnityEngine;

// 날아가는 도끼의 크기(순수). 베는 범위 강화가 던진 도끼에도 붙는다.
public static class ThrownAxeSize
{
    /// <summary>판정 반지름. 지금 베는 반지름과 같고, 기본 반지름보다 작아지지 않는다.</summary>
    public static float Radius(float _baseRadius, float _attackRadius)
    {
        return Mathf.Max(_baseRadius, _attackRadius);
    }

    /// <summary>모델 크기 배율. 판정만큼 커지되 화면을 가리지 않게 _maxScale에서 멈춘다.</summary>
    public static float Scale(float _baseRadius, float _radius, float _maxScale)
    {
        return _baseRadius > 0f ? Mathf.Clamp(_radius / _baseRadius, 1f, Mathf.Max(1f, _maxScale)) : 1f;
    }
}
