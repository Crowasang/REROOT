using NUnit.Framework;
using UnityEngine;

// 카메라의 좌우 회전만 이동 기준으로 내보낸다(내려다보는 각도는 빼고).
public class GameCameraTests
{
    [Test]
    public void PlanarRotation_IgnoresPitch()
    {
        GameObject _go = new("GameCamera");
        _go.transform.rotation = Quaternion.Euler(38f, 45f, 0f);
        GameCamera _camera = _go.AddComponent<GameCamera>();

        Vector3 _forward = _camera.PlanarRotation * Vector3.forward;
        Object.DestroyImmediate(_go);

        Assert.Less(Vector3.Distance(new Vector3(0.7071f, 0f, 0.7071f), _forward), 0.001f, $"실제 {_forward}");
    }
}
