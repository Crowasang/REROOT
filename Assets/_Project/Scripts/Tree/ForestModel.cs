using UnityEngine;

/// <summary>
/// 숲 모델 한 종류의 나눠 쓰는 부분(플라이웨이트): 메시, 정화 재질, 프리팹 루트 기준 행렬.
/// 나무·소품 한 그루는 이 하나를 함께 쓰고 자기 위치만 따로 가진다.
/// </summary>
public sealed class ForestModel
{
    public Mesh Mesh { get; }
    public Material Material { get; }
    /// <summary>모델 → 프리팹 루트(크기 1). 한 그루의 행렬 = 배치 × Local.</summary>
    public Matrix4x4 Local { get; }
    /// <summary>크기 1일 때 땅에서 꼭대기까지(m)</summary>
    public float Height { get; }

    public ForestModel(Mesh _mesh, Material _material, Matrix4x4 _local)
    {
        Mesh = _mesh;
        Material = _material;
        Local = _local;

        Bounds _bounds = _mesh.bounds;
        for (int _corner = 0; _corner < 8; _corner++)
        {
            Vector3 _point = _bounds.center + Vector3.Scale(_bounds.extents, new Vector3(
                (_corner & 1) == 0 ? -1f : 1f, (_corner & 2) == 0 ? -1f : 1f, (_corner & 4) == 0 ? -1f : 1f));
            Height = Mathf.Max(Height, _local.MultiplyPoint3x4(_point).y);
        }
    }
}
