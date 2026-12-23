using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 일꾼 모델의 점을 줄인 게임용 메시를 만든다. 뼈를 따라 움직이는 메시는 점마다 매 프레임 계산하므로 점 수가 곧 부담이다.
// 얼굴(눈·코·입)은 줄이면 바로 티가 나서 원본 그대로 두고, 나머지만 유니티 메시 LOD 한 단계로 줄인다.
// 노멀맵을 안 쓰므로 탄젠트도 넣지 않는다.
public static class CrewMeshReducer
{
    private const string OUTPUT = "Assets/_Project/Art/Varco/Crew/Crew_LowPoly_Game.asset";

    /// <summary>모델에서 줄인 메시를 만들어 에셋으로 저장하고 돌려준다.</summary>
    public static Mesh Build(GameObject _model)
    {
        SkinnedMeshRenderer _renderer = _model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Mesh _source = _renderer.sharedMesh;
        SplitFace(_renderer, out List<int> _triangles, out List<int> _rest);

        Mesh _body = Object.Instantiate(_source);
        _body.triangles = _rest.ToArray();
        MeshLodUtility.GenerateMeshLods(_body, 2);
        _triangles.AddRange(ReadLod(_body, 1));
        Object.DestroyImmediate(_body);

        Mesh _reduced = Compact(_source, _triangles);
        Mesh _saved = AssetDatabase.LoadAssetAtPath<Mesh>(OUTPUT);
        if (_saved == null)
        {
            AssetDatabase.CreateAsset(_reduced, OUTPUT);
            _saved = _reduced;
        }
        else
        {
            // 프리팹 연결(GUID)이 끊기지 않게 내용만 바꾼다.
            EditorUtility.CopySerialized(_reduced, _saved);
            Object.DestroyImmediate(_reduced);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[CrewMeshReducer] 점 {_source.vertexCount} → {_saved.vertexCount}");
        return _saved;
    }

    // 코(가운데에서 가장 앞으로 나온 점)를 찾아 그 둘레 상자 안의 삼각형을 얼굴로 친다. 크기는 키에 대한 비율이다.
    private static void SplitFace(SkinnedMeshRenderer _renderer, out List<int> _face, out List<int> _rest)
    {
        GameObject _copy = Object.Instantiate(_renderer.transform.root.gameObject);
        SkinnedMeshRenderer _posed = _copy.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var _baked = new Mesh();
        _posed.BakeMesh(_baked, true);
        Vector3[] _points = _baked.vertices.Select(_point => _posed.transform.TransformPoint(_point)).ToArray();
        Object.DestroyImmediate(_baked);
        Object.DestroyImmediate(_copy);

        float _bottom = _points.Min(_point => _point.y);
        float _height = _points.Max(_point => _point.y) - _bottom;
        Vector3 _nose = _points
            .Where(_point => Mathf.Abs(_point.x) < 0.04f * _height && _point.y > _bottom + 0.55f * _height && _point.y < _bottom + 0.75f * _height)
            .OrderByDescending(_point => _point.z)
            .First();
        bool[] _isFace = _points
            .Select(_point => Mathf.Abs(_point.x - _nose.x) < 0.17f * _height
                && _point.y > _nose.y - 0.06f * _height
                && _point.y < _nose.y + 0.13f * _height
                && _point.z > _nose.z - 0.16f * _height)
            .ToArray();

        _face = new List<int>();
        _rest = new List<int>();
        int[] _all = _renderer.sharedMesh.triangles;
        for (int i = 0; i < _all.Length; i += 3)
        {
            bool _isInside = _isFace[_all[i]] && _isFace[_all[i + 1]] && _isFace[_all[i + 2]];
            (_isInside ? _face : _rest).AddRange(new[] { _all[i], _all[i + 1], _all[i + 2] });
        }
    }

    private static List<int> ReadLod(Mesh _mesh, int _level)
    {
        MeshLodRange _range = _mesh.GetLod(0, _level);
        var _result = new List<int>((int)_range.indexCount);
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

    // 삼각형이 쓰는 점만 남긴다.
    private static Mesh Compact(Mesh _source, List<int> _triangles)
    {
        var _newIndex = new Dictionary<int, int>();
        var _kept = new List<int>();
        int[] _remapped = new int[_triangles.Count];
        for (int i = 0; i < _triangles.Count; i++)
        {
            if (!_newIndex.TryGetValue(_triangles[i], out int _index))
            {
                _index = _kept.Count;
                _newIndex.Add(_triangles[i], _index);
                _kept.Add(_triangles[i]);
            }

            _remapped[i] = _index;
        }

        Vector3[] _vertices = _source.vertices;
        Vector3[] _normals = _source.normals;
        Vector2[] _uvs = _source.uv;
        BoneWeight[] _weights = _source.boneWeights;
        var _mesh = new Mesh
        {
            name = "Crew_LowPoly_Game",
            vertices = _kept.Select(_index => _vertices[_index]).ToArray(),
            normals = _kept.Select(_index => _normals[_index]).ToArray(),
            uv = _kept.Select(_index => _uvs[_index]).ToArray(),
            boneWeights = _kept.Select(_index => _weights[_index]).ToArray(),
            bindposes = _source.bindposes,
            triangles = _remapped,
            bounds = _source.bounds,
        };
        MeshUtility.Optimize(_mesh);
        return _mesh;
    }
}
