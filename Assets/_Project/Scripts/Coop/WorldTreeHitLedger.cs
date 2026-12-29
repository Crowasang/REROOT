using System;

// 세계수 맞은 횟수(순수 계산, 서버). (접속 인원 × 사람당 횟수)번 맞으면 쓰러진다. 치는 도중 누가 나가면 필요한 횟수가 줄어 그 순간 쓰러질 수 있다.
// 맞은 횟수는 저장하지 않는다(다시 열면 처음부터).
public sealed class WorldTreeHitLedger
{
    private bool _isFelled;

    public int Hits { get; private set; }

    public bool IsFelled => _isFelled;

    /// <summary>마지막에 친 사람(엔딩 연출에서 씨앗을 심는 사람)</summary>
    public ulong LastHitter { get; private set; }

    /// <summary>한 번 맞는다. 이번 타격으로 쓰러졌으면 true(처음 한 번만).</summary>
    public bool Hit(ulong _attacker, int _players, int _hitsPerPlayer)
    {
        Hits++;
        LastHitter = _attacker;
        if (_isFelled || Hits < Math.Max(1, _players) * Math.Max(1, _hitsPerPlayer))
        {
            return false;
        }

        _isFelled = true;
        return true;
    }

    /// <summary>쓰러지기까지 맞은 비율(0~1). 쓰러졌으면 1.</summary>
    public float Ratio(int _players, int _hitsPerPlayer)
    {
        return _isFelled ? 1f : Math.Min(1f, Hits / (float)(Math.Max(1, _players) * Math.Max(1, _hitsPerPlayer)));
    }

    public void Reset()
    {
        Hits = 0;
        _isFelled = false;
    }
}
