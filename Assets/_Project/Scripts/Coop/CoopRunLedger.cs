using System;

// 협동 환생 규칙(순수 계산). 돈으로 REROOT를 사고(비용 = 기본 × 배율^환생 횟수), 이번 판에 벤 나무 수로 씨앗을 받는다.
// 환생 횟수에 상한은 없다. REROOT 화면 중(Rerooting)에는 다시 환생하지 못하고 나무 수도 세지 않는다.
public sealed class CoopRunLedger
{
    private readonly int _baseCost;
    private readonly float _costGrowth;
    private readonly int _treesPerSeed;

    public CoopRunLedger(int _baseCost, float _costGrowth, int _treesPerSeed)
    {
        this._baseCost = _baseCost;
        this._costGrowth = _costGrowth;
        this._treesPerSeed = _treesPerSeed;
    }

    public CoopRunState State { get; private set; } = CoopRunState.Playing;
    public int PrestigeCount { get; private set; }
    public int TreesFelled { get; private set; }

    /// <summary>환생 스킬(씨앗 강화)을 다 사서 REROOT가 막힌 마지막 숲인지</summary>
    public bool IsFinalForest { get; private set; }

    /// <summary>마지막 숲 여부를 정한다(씨앗 강화 단계가 바뀔 때마다 판 동기화가 다시 계산해 넣는다).</summary>
    public void SetFinalForest(bool _isFinal)
    {
        IsFinalForest = _isFinal;
    }

    /// <summary>다음 REROOT 비용 = round(기본 × 배율^환생 횟수). long 범위를 넘으면 long.MaxValue.</summary>
    public long RerootCost
    {
        get
        {
            double _cost = Math.Round(_baseCost * Math.Pow(_costGrowth, PrestigeCount));
            return _cost >= long.MaxValue ? long.MaxValue : (long)Math.Max(0d, _cost);
        }
    }

    /// <summary>지금 REROOT하면 받을 씨앗 = 벤 나무 수 / 나무당 씨앗(내림).</summary>
    public int SeedsPreview => _treesPerSeed <= 0 ? 0 : TreesFelled / _treesPerSeed;

    /// <summary>나무 하나를 벴다. 베는 중(Playing)일 때만 센다.</summary>
    public void CountFelled()
    {
        if (State == CoopRunState.Playing)
        {
            TreesFelled++;
        }
    }

    /// <summary>돈이 비용 이상이고 베는 중이면 환생한다. _cost·_seeds는 환생 전 값(써야 할 돈, 받을 씨앗).</summary>
    public bool TryReroot(long _money, out long _cost, out int _seeds)
    {
        _cost = RerootCost;
        _seeds = SeedsPreview;
        if (State != CoopRunState.Playing || IsFinalForest || _money < _cost)
        {
            return false;
        }

        State = CoopRunState.Rerooting;
        PrestigeCount++;
        TreesFelled = 0;
        return true;
    }

    /// <summary>베는 중에 숲의 쓰러진 나무 수가 숲 나무 수에 닿으면 "다 벴음"(Cleared)으로 바꾼다. 처음 바뀐 순간에만 true.</summary>
    public bool TryClear(int _felled, int _forestTrees)
    {
        if (State != CoopRunState.Playing || _forestTrees <= 0 || _felled < _forestTrees)
        {
            return false;
        }

        State = CoopRunState.Cleared;
        return true;
    }

    /// <summary>다 벤 뒤 세계수가 쓰러지면 씨앗 심기 연출(Planting). 처음 바뀐 순간에만 true.</summary>
    public bool TryPlant()
    {
        if (State != CoopRunState.Cleared)
        {
            return false;
        }

        State = CoopRunState.Planting;
        return true;
    }

    /// <summary>심기 연출이 끝나면 엔딩(Ended). 세계수도 한 그루로 센다(HUD 1,000,000 / 1,000,000). 처음 바뀐 순간에만 true.</summary>
    public bool TryEnd()
    {
        if (State != CoopRunState.Planting)
        {
            return false;
        }

        State = CoopRunState.Ended;
        TreesFelled++;
        return true;
    }

    /// <summary>REROOT 화면에서 다음 판을 시작한다.</summary>
    public bool TryStart()
    {
        if (State != CoopRunState.Rerooting)
        {
            return false;
        }

        State = CoopRunState.Playing;
        return true;
    }

    /// <summary>개발용 되돌리기: 다 벴음(Cleared)·엔딩(Ended)에서 Cleared 또는 Playing으로. 엔딩에서 되돌리면 세계수 한 그루를 다시 빼서
    /// 여러 번 되풀이해도 나무 수가 그대로다. 심기 연출 중에는 Playing으로만, 베는 중에는 false.</summary>
    public bool TryRewind(CoopRunState _target)
    {
        // 심기 연출 중에는 베는 중으로만 되돌릴 수 있다(연출이 막혔을 때 빠져나오기).
        bool _isRewindable = State == CoopRunState.Cleared || State == CoopRunState.Ended
            || (State == CoopRunState.Planting && _target == CoopRunState.Playing);
        bool _isTarget = _target == CoopRunState.Cleared || _target == CoopRunState.Playing;
        if (!_isRewindable || !_isTarget)
        {
            return false;
        }

        if (State == CoopRunState.Ended)
        {
            TreesFelled = Math.Max(0, TreesFelled - 1);
        }

        State = _target;
        return true;
    }

    /// <summary>참가자 화면용: 호스트가 보낸 값으로 맞춘다.</summary>
    public void Restore(CoopRunState _state, int _prestigeCount, int _treesFelled)
    {
        State = _state;
        PrestigeCount = Math.Max(0, _prestigeCount);
        TreesFelled = Math.Max(0, _treesFelled);
    }
}
