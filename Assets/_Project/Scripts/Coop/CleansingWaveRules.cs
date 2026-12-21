using UnityEngine;

// 정화의 물결(R)을 쓸 수 있는지와 유물이 받는 피해(순수).
public static class CleansingWaveRules
{
    public static bool IsUnlocked(float _evaluated) => _evaluated >= 1f;

    /// <summary>숲을 베는 중이거나 다 벤 뒤, 세계수 구역 밖에서만 쓴다. 못 쓰면 쿨타임도 돌지 않는다.</summary>
    public static bool CanCast(bool _unlocked, bool _ready, CoopRunState _state, bool _inPlainZone)
    {
        bool _isRunning = _state == CoopRunState.Playing || _state == CoopRunState.Cleared;
        return _unlocked && _ready && _isRunning && !_inPlainZone;
    }

    /// <summary>유물은 쓰러뜨리지 않고 보통 한 대만큼만 친다(찾아서 베는 재미를 남긴다).</summary>
    public static int RelicDamage(float _evaluatedAttackDamage) => Mathf.Max(1, Mathf.RoundToInt(_evaluatedAttackDamage));
}
