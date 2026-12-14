using UnityEngine;

// 안개 경계 알림을 띄울 때인지 정한다. 다가오는 순간에만 true라 벽에 붙어 있어도 알림이 계속 뜨지 않는다.
// 남은 나무가 없거나 판이 진행 중이 아니면(엔딩 뒤 숲이 새로 깔린 세이브, 환생 중) 띄우지 않는다.
public sealed class WorldTreeGate
{
    private readonly float _mistRadius;
    private readonly float _warnDistance;
    private bool _wasNear;

    public WorldTreeGate(float _mistRadius, float _warnDistance)
    {
        this._mistRadius = _mistRadius;
        this._warnDistance = _warnDistance;
    }

    /// <summary>이번 확인에서 알림을 띄워야 하면 true. _isPlaying = 판 상태가 Playing인지.</summary>
    public bool Check(Vector3 _player, Vector3 _tree, int _remaining, bool _isPlaying)
    {
        bool _isNear = WorldTreeMath.IsNear(_player, _tree, _mistRadius, _warnDistance);
        bool _isEnter = _isNear && !_wasNear;
        _wasNear = _isNear;
        return _isEnter && _remaining > 0 && _isPlaying;
    }
}
