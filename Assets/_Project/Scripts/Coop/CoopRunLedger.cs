using System;

// 협동 판 규칙(순수 계산). 벤 나무 수를 세고, 숲을 다 베면 다 벴음(Cleared) → 세계수를 베면 심기(Planting) → 엔딩(Ended).
// 환생(REROOT)은 없다(유물 나무가 씨앗을 준다). 옛 세이브의 REROOT 화면 상태는 베는 중으로 이어간다.
public sealed class CoopRunLedger
{
    public CoopRunState State { get; private set; } = CoopRunState.Playing;
    public int TreesFelled { get; private set; }

    /// <summary>나무 하나를 벴다. 베는 중(Playing)일 때만 센다.</summary>
    public void CountFelled()
    {
        if (State == CoopRunState.Playing)
        {
            TreesFelled++;
        }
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

    /// <summary>세이브·호스트가 보낸 값으로 맞춘다. 옛 세이브의 REROOT 화면(Rerooting)은 베는 중으로 바꾼다.</summary>
    public void Restore(CoopRunState _state, int _treesFelled)
    {
        State = _state == CoopRunState.Rerooting ? CoopRunState.Playing : _state;
        TreesFelled = Math.Max(0, _treesFelled);
    }
}
