using System.Collections.Generic;

// 나무에서 나온 목재 양을 바닥에 떨굴 조각별 양으로 나눈다.
public static class WoodDrop
{
    /// <summary>조각별 양을 _results에 채운다(먼저 비운다). 나머지는 마지막 조각이 가진다. 조각이 _maxChunks를 넘게 되면 조각 하나를 키운다(0 이하면 제한 없음).</summary>
    public static void Split(int _totalWood, int _woodPerChunk, int _maxChunks, List<int> _results)
    {
        _results.Clear();
        if (_totalWood <= 0)
        {
            return;
        }

        // 조각 크기가 0 이하면 한 조각으로 몰아 무한 반복을 막는다.
        int _size = _woodPerChunk > 0 ? _woodPerChunk : _totalWood;
        if (_maxChunks > 0)
        {
            // 올림 나눗셈. int 최대 근처의 큰 양에서도 넘치지 않게 long으로 센다.
            _size = (int)System.Math.Max(_size, ((long)_totalWood + _maxChunks - 1) / _maxChunks);
        }

        int _remaining = _totalWood;
        while (_remaining > 0)
        {
            int _amount = _remaining < _size ? _remaining : _size;
            _results.Add(_amount);
            _remaining -= _amount;
        }
    }
}
