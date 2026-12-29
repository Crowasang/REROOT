using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 메시 단계(Mesh LOD)를 단계마다 따로 된 메시로 나눈다(순수). 한꺼번에 그리기(Graphics.RenderMeshInstanced)는
// RenderParams.forceMeshLod를 무시하고 늘 가장 자세한 0단계를 그린다. 단순한 단계를 그리려면 그 단계만 담은 메시가 있어야 한다.
public static class MeshLodSplitter
{
    /// <summary>
    /// 0번은 원본, i번은 i단계만 담은 새 메시(부른 쪽이 없앤다). 단계가 없거나 읽을 수 없는 메시(Read/Write 꺼짐)면 원본 하나만 준다.
    /// 서브메시는 첫 번째만 본다.
    /// </summary>
    public static Mesh[] Split(Mesh _mesh)
    {
        if (_mesh.lodCount <= 1 || !_mesh.isReadable)
        {
            return new[] { _mesh };
        }

        Vector3[] _vertices = _mesh.vertices;
        Vector3[] _normals = _mesh.normals;
        Vector4[] _tangents = _mesh.tangents;
        Vector2[] _uvs = _mesh.uv;
        Mesh[] _parts = new Mesh[_mesh.lodCount];
        _parts[0] = _mesh;
        for (int _level = 1; _level < _parts.Length; _level++)
        {
            List<int> _kept = new();
            int[] _triangles = Compact(ReadTriangles(_mesh, _level), _kept);
            Mesh _part = new() { name = $"{_mesh.name} (LOD{_level})", vertices = Pick(_vertices, _kept) };
            // 없는 값은 빈 배열이라 넣지 않는다.
            if (_normals.Length > 0)
            {
                _part.normals = Pick(_normals, _kept);
            }

            if (_tangents.Length > 0)
            {
                _part.tangents = Pick(_tangents, _kept);
            }

            if (_uvs.Length > 0)
            {
                _part.uv = Pick(_uvs, _kept);
            }

            _part.triangles = _triangles;
            _part.bounds = _mesh.bounds;
            _part.UploadMeshData(true);
            _parts[_level] = _part;
        }

        return _parts;
    }

    /// <summary>_mesh의 _level단계 삼각형(점 번호 셋씩). 읽을 수 있는 메시여야 한다.</summary>
    public static List<int> ReadTriangles(Mesh _mesh, int _level)
    {
        MeshLodRange _range = _mesh.GetLod(0, _level);
        List<int> _result = new((int)_range.indexCount);
        using Mesh.MeshDataArray _data = Mesh.AcquireReadOnlyMeshData(_mesh);
        if (_mesh.indexFormat == IndexFormat.UInt16)
        {
            NativeArray<ushort> _indices = _data[0].GetIndexData<ushort>();
            for (int i = 0; i < _range.indexCount; i++)
            {
                _result.Add(_indices[(int)_range.indexStart + i]);
            }
        }
        else
        {
            NativeArray<uint> _indices = _data[0].GetIndexData<uint>();
            for (int i = 0; i < _range.indexCount; i++)
            {
                _result.Add((int)_indices[(int)_range.indexStart + i]);
            }
        }

        return _result;
    }

    /// <summary>삼각형이 쓰는 점만 _kept에 순서대로 담고, 새 점 번호로 바꾼 삼각형을 돌려준다.</summary>
    public static int[] Compact(IReadOnlyList<int> _triangles, List<int> _kept)
    {
        Dictionary<int, int> _newIndex = new();
        int[] _remapped = new int[_triangles.Count];
        for (int i = 0; i < _remapped.Length; i++)
        {
            if (!_newIndex.TryGetValue(_triangles[i], out int _index))
            {
                _index = _kept.Count;
                _newIndex.Add(_triangles[i], _index);
                _kept.Add(_triangles[i]);
            }

            _remapped[i] = _index;
        }

        return _remapped;
    }

    private static T[] Pick<T>(T[] _values, List<int> _kept)
    {
        T[] _picked = new T[_kept.Count];
        for (int i = 0; i < _picked.Length; i++)
        {
            _picked[i] = _values[_kept[i]];
        }

        return _picked;
    }
}
