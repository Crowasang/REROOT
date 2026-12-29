using UnityEngine;

// 목재 회수 계산(순수). 가져갈 양 = 가방 × 비율(올림, 가방 수를 넘지 않음), 회수 시각 = 간격마다 한 번.
public static class WoodRecall
{
    /// <summary>가방 수 × 비율(올림, 가방 수를 넘지 않음). 비율 0 이하면 0.</summary>
    public static int TakeAmount(int _backpackCount, float _ratio)
    {
        if (_backpackCount <= 0 || _ratio <= 0f)
        {
            return 0;
        }

        return Mathf.Min(_backpackCount, Mathf.CeilToInt(_backpackCount * Mathf.Min(_ratio, 1f) - 0.0001f));
    }

    /// <summary>서버 시각으로 회수할 때를 센다. 꺼지면 잊고, 다시 켜지면 한 간격을 처음부터 기다린다.</summary>
    public sealed class Timer
    {
        private bool _isRunning;
        private double _nextAt;

        /// <summary>지금 회수할 때면 true(다음 회수는 now + interval). 간격이 줄면 남은 시간도 새 간격 안으로 줄인다.</summary>
        public bool Tick(double _now, float _interval, bool _isEnabled)
        {
            if (!_isEnabled)
            {
                _isRunning = false;
                return false;
            }

            double _intervalSeconds = Mathf.Max(0.1f, _interval);
            if (!_isRunning)
            {
                _isRunning = true;
                _nextAt = _now + _intervalSeconds;
                return false;
            }

            if (_nextAt > _now + _intervalSeconds)
            {
                _nextAt = _now + _intervalSeconds;
            }

            if (_now < _nextAt)
            {
                return false;
            }

            _nextAt = _now + _intervalSeconds;
            return true;
        }
    }
}
