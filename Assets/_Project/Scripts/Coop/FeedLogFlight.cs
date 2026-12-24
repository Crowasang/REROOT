using UnityEngine;

// 분쇄기에 넣는 통나무 하나의 비행(순수 계산). 시각을 주면 그 순간의 자리·회전·크기를 돌려준다.
// 통나무마다 트윈과 Transform을 만들지 않으므로, 여러 명이 계속 넣어도 메모리가 새로 생기지 않는다.
public readonly struct FeedLogFlight
{
    private static readonly Vector3 SPIN = new(360f, 180f, 0f);

    private readonly Vector3 _from;
    private readonly Vector3 _to;
    private readonly Quaternion _rotation;
    private readonly Vector3 _scale;
    private readonly float _startScale;
    private readonly float _startAt;
    private readonly float _duration;
    private readonly float _jump;
    private readonly float _growPortion;

    /// <summary>_startAt에 _from을 떠나 _duration초 뒤 _to에 닿는다. _startScale 배로 작게 시작해 비행의 _growPortion 동안 _scale로 커진다.</summary>
    public FeedLogFlight(Vector3 _from, Vector3 _to, Quaternion _rotation, Vector3 _scale, float _startScale, float _startAt, float _duration, float _jump, float _growPortion)
    {
        this._from = _from;
        this._to = _to;
        this._rotation = _rotation;
        this._scale = _scale;
        this._startScale = _startScale;
        this._startAt = _startAt;
        this._duration = Mathf.Max(0.01f, _duration);
        this._jump = _jump;
        this._growPortion = Mathf.Max(0.01f, _growPortion);
    }

    public bool IsDone(float _now) => _now > _startAt + _duration;

    /// <summary>_now의 그릴 자리. 아직 출발 전이면 false(그리지 않는다).</summary>
    public bool TryGetMatrix(float _now, out Matrix4x4 _matrix)
    {
        if (_now < _startAt)
        {
            _matrix = default;
            return false;
        }

        float _t = Mathf.Clamp01((_now - _startAt) / _duration);
        float _eased = EaseOut(_t);
        Vector3 _position = Vector3.Lerp(_from, _to, _t);
        // 높이는 어깨 위로 먼저 솟았다가 투입구로 떨어진다.
        _position.y = Mathf.Lerp(_from.y, _to.y, _eased) + _jump * 4f * _t * (1f - _t);
        float _size = Mathf.Lerp(_startScale, 1f, EaseOut(Mathf.Clamp01(_t / _growPortion)));
        _matrix = Matrix4x4.TRS(_position, _rotation * Quaternion.Euler(SPIN * _eased), _scale * _size);
        return true;
    }

    private static float EaseOut(float _t) => _t * (2f - _t);
}
