using UnityEngine;

// 협동 스폰 자리 계산(순수 계산). 호스트(0번)는 가운데, 다른 사람은 가운데 둘레 8자리에 나눠 선다.
public static class SpawnOffset
{
    private const int SEATS_PER_RING = 4;
    private const int RING_COUNT = 2;

    /// <summary>접속 번호에 맞는 가운데로부터의 수평 거리. 안쪽 고리 4자리(간격 1배), 바깥 고리 4자리(간격 2배, 45도 어긋남)를 돌려 쓴다.</summary>
    public static Vector3 For(ulong _clientId, float _spacing)
    {
        if (_clientId == 0)
        {
            return Vector3.zero;
        }

        int _seat = (int)((_clientId - 1) % (SEATS_PER_RING * RING_COUNT));
        int _ring = _seat / SEATS_PER_RING;
        float _angle = (_seat % SEATS_PER_RING) * (360f / SEATS_PER_RING) + _ring * (180f / SEATS_PER_RING);
        return Quaternion.Euler(0f, _angle, 0f) * Vector3.forward * (_spacing * (_ring + 1));
    }
}
