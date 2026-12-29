// 정화의 물결(R)을 쓸 수 있는지(순수).
public static class CleansingWaveRules
{
    public static bool IsUnlocked(float _evaluated) => _evaluated >= 1f;

    /// <summary>숲을 베는 중이거나 다 벤 뒤, 세계수 구역 밖에서만 쓴다. 못 쓰면 쿨타임도 돌지 않는다.</summary>
    public static bool CanCast(bool _unlocked, bool _ready, CoopRunState _state, bool _inPlainZone)
    {
        bool _isRunning = _state == CoopRunState.Playing || _state == CoopRunState.Cleared;
        return _unlocked && _ready && _isRunning && !_inPlainZone;
    }
}
