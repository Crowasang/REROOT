using UnityEngine;

// 플레이어가 바라보는 방향(XZ, 길이 1). 움직이면 그쪽을 보고, 고정된 동안(베는 중)에는
// 이동해도 방향이 그대로다. 북쪽을 베며 S를 누르면 북쪽을 본 채 뒤로 물러난다.
public sealed class PlayerFacing
{
    // 이보다 작은 입력(스틱 떨림)으로는 방향을 바꾸지 않는다.
    private const float MOVE_THRESHOLD_SQR = 0.01f;

    public PlayerFacing(Vector3 _initial)
    {
        Direction = _initial.normalized;
    }

    public Vector3 Direction { get; private set; }
    public bool IsLocked { get; private set; }

    public void OnMove(Vector3 _moveDirection)
    {
        if (!IsLocked && _moveDirection.sqrMagnitude > MOVE_THRESHOLD_SQR)
        {
            Direction = _moveDirection.normalized;
        }
    }

    /// <summary>자동 조준: 고정 중이어도 이 방향으로 돌린다(고정은 유지).</summary>
    public void Aim(Vector3 _direction)
    {
        _direction.y = 0f;
        if (_direction.sqrMagnitude > MOVE_THRESHOLD_SQR)
        {
            Direction = _direction.normalized;
        }
    }

    public void Lock()
    {
        IsLocked = true;
    }

    /// <summary>고정을 푼다. 움직이는 중이면 바로 그 방향을 본다.</summary>
    public void Unlock(Vector3 _currentMove)
    {
        IsLocked = false;
        OnMove(_currentMove);
    }
}
