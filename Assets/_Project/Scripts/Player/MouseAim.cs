using UnityEngine;

// 마우스 조준 계산. 화면의 마우스 광선이 캐릭터 높이의 수평면과 만나는 점을 향하는 수평 방향을 돌려준다.
// 카메라 각도와 상관없이 광선으로 계산하므로 탑다운·쿼터뷰 모두 그대로 맞는다.
// 광선이 평면과 만나지 않거나 캐릭터 바로 위를 가리키면 기존 방향(fallback)을 그대로 쓴다.
public static class MouseAim
{
    // 이보다 가까운 점은 방향을 정할 수 없어서 기존 방향을 쓴다.
    private const float MIN_DISTANCE_SQR = 0.0001f;

    public static Vector3 Direction(Ray _ray, Vector3 _origin, Vector3 _fallback)
    {
        Plane _ground = new(Vector3.up, _origin);
        if (!_ground.Raycast(_ray, out float _distance))
        {
            return _fallback;
        }

        Vector3 _offset = _ray.GetPoint(_distance) - _origin;
        _offset.y = 0f;
        return _offset.sqrMagnitude > MIN_DISTANCE_SQR ? _offset.normalized : _fallback;
    }
}
