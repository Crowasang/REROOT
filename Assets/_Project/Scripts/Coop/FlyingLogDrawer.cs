using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 잠깐 날아다니는 작은 통나무를 렌더러 없이 그린다(그림자 없음). MeshRenderer로 두면 켜지고 꺼질 때마다
// GPU Resident Drawer가 숲 전체의 그리기 목록을 다시 만들어 CPU가 치솟는다. 자리만 가진 Transform을 받아 매 프레임 직접 그린다.
public sealed class FlyingLogDrawer
{
    private readonly Mesh _mesh;
    private readonly RenderParams _params;

    public FlyingLogDrawer(Mesh _mesh, Material _material, int _layer, bool _receiveShadows)
    {
        this._mesh = _mesh;
        _params = new RenderParams(_material)
        {
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = _receiveShadows,
            layer = _layer,
        };
    }

    public void Draw(Transform _log) => Graphics.RenderMesh(_params, _mesh, 0, _log.localToWorldMatrix);

    public void Draw(List<Transform> _logs)
    {
        foreach (Transform _log in _logs)
        {
            Draw(_log);
        }
    }
}
