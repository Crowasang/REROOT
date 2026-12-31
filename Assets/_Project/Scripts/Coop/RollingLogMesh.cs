using UnityEngine;

// 통나무 모델을 길이 1(X축), 반지름 1로 맞추는 계산(순수). 가장 긴 축을 길이로 본다.
public static class RollingLogMesh
{
    public static Matrix4x4 Unit(Bounds _bounds)
    {
        Vector3 _size = _bounds.size;
        Quaternion _lay = Quaternion.identity;
        if (_size.y >= _size.x && _size.y >= _size.z)
        {
            _lay = Quaternion.Euler(0f, 0f, -90f);
        }
        else if (_size.z > _size.x)
        {
            _lay = Quaternion.Euler(0f, 90f, 0f);
        }

        Vector3 _laid = _lay * _size;
        Vector3 _scale = new(1f / Mathf.Abs(_laid.x), 2f / Mathf.Abs(_laid.y), 2f / Mathf.Abs(_laid.z));
        return Matrix4x4.Scale(_scale) * Matrix4x4.Rotate(_lay) * Matrix4x4.Translate(-_bounds.center);
    }
}
