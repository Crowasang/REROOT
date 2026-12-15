// 일꾼 번호(타격 기록용 id). 플레이어 clientId(0부터 작은 수)와 겹치지 않게 ulong 맨 끝에서 거꾸로 센다.
public static class CrewIds
{
    public const int MAX_SLOTS = 64;

    /// <summary>일꾼 순번 → 타격 기록용 id.</summary>
    public static ulong ToAttackerId(int _slot)
    {
        return ulong.MaxValue - (ulong)_slot;
    }

    /// <summary>타격 기록용 id가 일꾼이면 순번을 돌려준다.</summary>
    public static bool TryGetSlot(ulong _attackerId, out int _slot)
    {
        ulong _offset = ulong.MaxValue - _attackerId;
        if (_offset < MAX_SLOTS)
        {
            _slot = (int)_offset;
            return true;
        }

        _slot = -1;
        return false;
    }
}
