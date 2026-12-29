// 엔딩 연출 시간표(순수 계산). 경과 시간(초) → 단계와 그 단계 안 진행도(0~1).
// 모든 컴퓨터가 서버 시각 기준 경과로 물으므로 늦게 들어온 사람도 같은 장면을 본다.
public sealed class EndingTimeline
{
    private readonly float[] _durations;
    private readonly double[] _starts;

    public EndingTimeline(EndingSettings _settings)
    {
        _durations = new[]
        {
            _settings.GlowSeconds, _settings.ToppleSeconds, _settings.ImpactSeconds,
            _settings.FadeOutSeconds, _settings.BlackSeconds, _settings.FadeInSeconds, _settings.WalkSeconds,
            _settings.PlantSeconds, _settings.SproutSeconds, _settings.RingSeconds, _settings.HoldSeconds,
            _settings.CreditsSeconds,
        };
        _starts = new double[_durations.Length + 1];
        for (int i = 0; i < _durations.Length; i++)
        {
            _starts[i + 1] = _starts[i] + _durations[i];
        }
    }

    public double TotalSeconds => _starts[_durations.Length];

    /// <summary>그 단계가 시작하는 경과 시간(Done = 전체 길이)</summary>
    public double StartOf(EndingPhase _phase)
    {
        return _starts[(int)_phase];
    }

    public EndingPhase PhaseAt(double _elapsed)
    {
        for (int i = 0; i < _durations.Length; i++)
        {
            if (_elapsed < _starts[i + 1])
            {
                return (EndingPhase)i;
            }
        }

        return EndingPhase.Done;
    }

    /// <summary>지금 단계 안에서 얼마나 왔는지(0~1). 길이 0인 단계와 Done은 1.</summary>
    public float ProgressAt(double _elapsed)
    {
        EndingPhase _phase = PhaseAt(_elapsed);
        if (_phase == EndingPhase.Done)
        {
            return 1f;
        }

        int i = (int)_phase;
        if (_durations[i] <= 0f)
        {
            return 1f;
        }

        double _t = (_elapsed - _starts[i]) / _durations[i];
        return (float)(_t < 0d ? 0d : _t > 1d ? 1d : _t);
    }
}
