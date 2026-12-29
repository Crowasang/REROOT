using System;
using System.Collections.Generic;

// 튀는 나무를 얼마나 자세히 그릴지 정한다(순수). 스킬 한 번에 수백 그루가 튀면 삼각형이 10배로 뛰므로,
// 멀수록, 한꺼번에 많이 튈수록 단순한 메시 단계(Mesh LOD)로 그린다.
public static class TreePopDetail
{
    /// <summary>거리 구간. _distances(오름차순, m)의 몇 번째 안쪽인지. 다 넘으면 마지막 구간(_distances 개수).</summary>
    public static int Band(float _sqrDistance, IReadOnlyList<float> _distances)
    {
        int _band = 0;
        while (_band < _distances.Count && _sqrDistance > _distances[_band] * _distances[_band])
        {
            _band++;
        }

        return _band;
    }

    /// <summary>메시 단계(0이 가장 자세함). 구간마다 한 단계씩, 튀는 수가 _crowdCount의 1배·4배를 넘을 때마다 한 단계씩 단순해진다.</summary>
    public static int Lod(int _band, int _popCount, int _crowdCount, int _lodCount)
    {
        int _crowd = _popCount >= _crowdCount * 4 ? 2 : _popCount >= _crowdCount ? 1 : 0;
        return Math.Clamp(_band + _crowd, 0, Math.Max(0, _lodCount - 1));
    }
}
