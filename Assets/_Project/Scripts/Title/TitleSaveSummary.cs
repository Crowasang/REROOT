using System;

// 메인 화면 이어하기 버튼에 적는 저장 요약(순수). 벤 수는 실제로 이어질 숲과 같게 센다(배치 버전이 다르면 새 숲이라 0).
public sealed class TitleSaveSummary
{
    private TitleSaveSummary(int _felled, int _goal, double _playSeconds, long _money, int _seeds)
    {
        Felled = _felled;
        Goal = _goal;
        PlaySeconds = _playSeconds;
        Money = _money;
        Seeds = _seeds;
    }

    public int Felled { get; }

    public int Goal { get; }

    public double PlaySeconds { get; }

    public long Money { get; }

    public int Seeds { get; }

    /// <summary>숲을 벤 비율(0~1)</summary>
    public float Ratio => Math.Min(1f, (float)Felled / Goal);

    /// <summary>저장 기록으로 만든다. 이어할 게 없으면 null.</summary>
    public static TitleSaveSummary From(CoopWorldData _world, int _treeGoal, int _layoutVersion)
    {
        return _world.HasProgress
            ? new TitleSaveSummary(_world.RestoredTreesFelled(_layoutVersion), Math.Max(1, _treeGoal), _world.PlaySeconds, _world.Money, _world.Seeds)
            : null;
    }
}
