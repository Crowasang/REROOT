using UnityEngine;

// 맞은 자리 위로 떠오르는 대미지 숫자. 보통은 흰색, 치명타는 빨간색으로 크게 보인다.
public interface IDamageNumberView
{
    void Show(Vector3 _worldPosition, int _amount, bool _isCritical);
}
