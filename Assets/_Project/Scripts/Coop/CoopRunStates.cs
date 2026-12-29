// 판 상태를 묶어 보는 규칙(여러 곳이 같은 기준을 쓰게).
public static class CoopRunStates
{
    /// <summary>숲 나무를 다 벤 뒤인지(다 벴음·심기 연출·엔딩 뒤): 보라 안개가 걷히고 세계수 구역이 켜진다.</summary>
    public static bool IsForestCleared(CoopRunState _state)
    {
        return _state is CoopRunState.Cleared or CoopRunState.Planting or CoopRunState.Ended;
    }

    /// <summary>세이브에 "엔딩을 봄"으로 남길지: 엔딩 뒤, 또는 심기 연출의 크레딧이 시작된 뒤(엔딩 시간이 멈춰 0보다 큼).
    /// 크레딧 도중 나가도 다시 열면 정화된 숲에서 이어진다.</summary>
    public static bool SavesAsEnded(CoopRunState _state, double _endingSeconds)
    {
        return _state == CoopRunState.Ended || (_state == CoopRunState.Planting && _endingSeconds > 0d);
    }

    /// <summary>세이브에 남길 벤 나무 수. 크레딧 중(엔딩을 봄으로 저장)에는 세계수(100만 번째)가 아직 장부에 없으므로(TryEnd 전) 하나 더한다.</summary>
    public static int SavedTreesFelled(CoopRunState _state, double _endingSeconds, int _felled)
    {
        return _state == CoopRunState.Planting && SavesAsEnded(_state, _endingSeconds) ? _felled + 1 : _felled;
    }

    /// <summary>세이브에 "다 벴음"으로 남길지. 크레딧 전에 나가면 다시 세계수를 벤다(엔딩을 봄이 먼저 복원된다).</summary>
    public static bool SavesAsCleared(CoopRunState _state)
    {
        return _state is CoopRunState.Cleared or CoopRunState.Planting;
    }
}
