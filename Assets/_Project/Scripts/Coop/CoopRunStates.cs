// 판 상태를 묶어 보는 규칙(여러 곳이 같은 기준을 쓰게).
public static class CoopRunStates
{
    /// <summary>숲 나무를 다 벤 뒤인지(다 벴음·심기 연출·엔딩 뒤): 보라 안개가 걷히고 세계수 구역이 켜진다.</summary>
    public static bool IsForestCleared(CoopRunState _state)
    {
        return _state is CoopRunState.Cleared or CoopRunState.Planting or CoopRunState.Ended;
    }

    /// <summary>세이브에 "다 벴음"으로 남길지. 심기 연출 중에 나가면 다시 세계수를 벤다(엔딩은 연출이 끝나야 저장).</summary>
    public static bool SavesAsCleared(CoopRunState _state)
    {
        return _state is CoopRunState.Cleared or CoopRunState.Planting;
    }
}
