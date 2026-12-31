using UnityEngine;
using UnityEngine.Rendering;

// 잠깐 날아다니는 작은 통나무를 렌더러 없이 그린다(그림자는 큰 통나무만 켠다). MeshRenderer로 두면 켜지고 꺼질 때마다
// GPU Resident Drawer가 숲 전체의 그리기 목록을 다시 만들어 CPU가 치솟는다. 자리(Transform이나 행렬)를 받아 매 프레임 직접 그린다.
public sealed class FlyingLogDrawer
{
    private readonly Mesh _mesh;
    private readonly RenderParams _params;

    public FlyingLogDrawer(Mesh _mesh, Material _material, int _layer, bool _receiveShadows, bool _castShadows = false)
    {
        this._mesh = _mesh;
        _params = new RenderParams(_material)
        {
            shadowCastingMode = _castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
            receiveShadows = _receiveShadows,
            layer = _layer,
        };
    }

    public void Draw(Transform _log) => Draw(_log.localToWorldMatrix);

    public void Draw(in Matrix4x4 _matrix) => Graphics.RenderMesh(_params, _mesh, 0, _matrix);
}
