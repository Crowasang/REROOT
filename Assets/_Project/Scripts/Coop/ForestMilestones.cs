// 숲을 일정 비율(10%)씩 벨 때마다 한 번 알릴지 정한다. 처음 받은 값(접속·불러오기)은 기준으로만 쓰고 알리지 않는다.
// 벤 수가 줄면(새 게임) 기준만 다시 잡는다. 100%는 숲이 열리는 연출이 따로 있어 알리지 않는다.
public sealed class ForestMilestones
{
    private readonly int _stepPercent;
    private int _lastStep = -1;

    public ForestMilestones(int _stepPercent)
    {
        this._stepPercent = _stepPercent < 1 ? 1 : _stepPercent;
    }

    /// <summary>새로 넘은 가장 높은 고비(%)를 돌려준다. 없으면 null.</summary>
    public int? Observe(int _felled, int _total)
    {
        if (_total <= 0)
        {
            return null;
        }

        int _step = StepOf(_felled, _total);
        bool _isFirst = _lastStep < 0;
        int _previous = _lastStep;
        _lastStep = _step;
        if (_isFirst || _step <= _previous)
        {
            return null;
        }

        return _step * _stepPercent;
    }

    // 넘은 고비 번호(10% 간격이면 0~9). 100%는 9로 둔다.
    private int StepOf(int _felled, int _total)
    {
        long _percent = (long)_felled * 100 / _total;
        int _maxStep = (100 - 1) / _stepPercent;
        int _step = (int)(_percent / _stepPercent);
        return _step > _maxStep ? _maxStep : _step < 0 ? 0 : _step;
    }
}
