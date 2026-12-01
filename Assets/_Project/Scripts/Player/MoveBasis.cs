using UnityEngine;

// 이동 입력(WASD)을 카메라 기준 월드 방향으로 바꾼다. W = 화면 위쪽, D = 화면 오른쪽.
// planarRotation은 카메라의 좌우 회전만 담은 값(수평면 기준)이라 결과는 항상 바닥(XZ) 위다.
public static class MoveBasis
{
    /// <summary>입력을 월드 방향으로 바꾼다. 대각선이 더 빠르지 않게 길이는 1 이하로 자른다.</summary>
    public static Vector3 ToWorld(Vector2 _input, Quaternion _planarRotation)
    {
        return Vector3.ClampMagnitude(_planarRotation * new Vector3(_input.x, 0f, _input.y), 1f);
    }
}
