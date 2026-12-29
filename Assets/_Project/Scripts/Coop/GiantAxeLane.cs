using UnityEngine;

// 길을 여는 도끼가 내는 길(순수): 쓴 자리에서 앞으로 뻗은 네모. 높이는 보지 않는다.
public readonly struct GiantAxeLane
{
    // 바로 위나 아래를 보면 앞이 어디인지 알 수 없다.
    private const float MIN_FLAT = 0.0001f;

    // 쓴 사람 옆에 붙은 나무도 베도록 길은 이만큼(m) 뒤에서 시작한다(판정만. 갈라짐은 쓴 자리에서 시작해 보인다).
    public const float BACK = 1f;

    // 줄기가 길에 걸친 나무까지 찾으려고 원을 넓히는 만큼(m)
    private const float TRUNK_MARGIN = 1f;

    private GiantAxeLane(Vector3 _origin, Vector3 _forward, float _length, float _width)
    {
        Origin = _origin;
        Forward = _forward;
        Length = _length;
        Width = _width;
    }

    public Vector3 Origin { get; }
    // 바닥 방향(길이 1)
    public Vector3 Forward { get; }
    public float Length { get; }
    public float Width { get; }

    /// <summary>길을 모두 덮는 원(나무를 넉넉하게 찾을 때 쓴다)</summary>
    public Vector3 Middle => Origin + Forward * ((Length - BACK) * 0.5f);
    public float QueryRadius => new Vector2(Length + BACK, Width).magnitude * 0.5f + TRUNK_MARGIN;

    /// <summary>보는 방향을 바닥에 눕혀 길을 만든다. 방향이 이상하거나(참가자가 보낸 값) 길이가 0이면(잠김) 실패.</summary>
    public static bool TryCreate(Vector3 _origin, Vector3 _forward, float _length, float _width, out GiantAxeLane _lane)
    {
        Vector2 _flat = new(_forward.x, _forward.z);
        float _size = _flat.magnitude;
        // NaN·무한대는 이 비교를 모두 통과하지 못한다.
        if (!(_size > MIN_FLAT && _size < float.MaxValue) || _length <= 0f || _width <= 0f)
        {
            _lane = default;
            return false;
        }

        _lane = new GiantAxeLane(_origin, new Vector3(_flat.x / _size, 0f, _flat.y / _size), _length, _width);
        return true;
    }

    /// <summary>쓴 자리에서 길을 따라 잰 바닥 거리(m). 등 뒤는 음수.</summary>
    public float Along(Vector3 _position)
    {
        Vector3 _offset = _position - Origin;
        return _offset.x * Forward.x + _offset.z * Forward.z;
    }

    /// <summary>줄기(반지름 trunkRadius)가 길에 닿으면 참.</summary>
    public bool Contains(Vector3 _position, float _trunkRadius)
    {
        float _along = Along(_position);
        Vector3 _offset = _position - Origin;
        float _side = _offset.x * Forward.z - _offset.z * Forward.x;
        return _along >= -BACK && _along <= Length && Mathf.Abs(_side) <= Width * 0.5f + _trunkRadius;
    }
}
