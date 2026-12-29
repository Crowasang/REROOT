using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 메시 단계(Mesh LOD)를 따로 된 메시로 나누기: Graphics.RenderMeshInstanced는 forceMeshLod를 무시하고 늘 0단계를 그린다.
public class MeshLodSplitterTests
{
    private readonly List<Object> _created = new();

    [TearDown]
    public void TearDown()
    {
        _created.ForEach(Object.DestroyImmediate);
        _created.Clear();
    }

    [Test]
    public void Split_GivesOneMeshPerLod_WithThatLodsTriangles()
    {
        Mesh _source = CreateBumpyGrid(4);

        Mesh[] _parts = Split(_source);

        Assert.AreEqual(_source.lodCount, _parts.Length);
        Assert.Greater(_parts.Length, 1, "시험용 메시에 단계가 있어야 한다");
        for (int i = 1; i < _parts.Length; i++)
        {
            Assert.AreEqual(_source.GetLod(0, i).indexCount, _parts[i].GetIndexCount(0), $"{i}단계 삼각형");
            Assert.AreEqual(1, _parts[i].lodCount);
        }
    }

    [Test]
    public void Split_KeepsOriginalMeshForFirstLod()
    {
        Mesh _source = CreateBumpyGrid(3);

        Assert.AreSame(_source, Split(_source)[0]);
    }

    [Test]
    public void Split_KeepsOnlyUsedVertices_WithTheirNormalsAndUvs()
    {
        Mesh _source = CreateBumpyGrid(4);
        var _known = new HashSet<(Vector3, Vector3, Vector2)>();
        Vector3[] _vertices = _source.vertices;
        Vector3[] _normals = _source.normals;
        Vector2[] _uvs = _source.uv;
        for (int i = 0; i < _vertices.Length; i++)
        {
            _known.Add((_vertices[i], _normals[i], _uvs[i]));
        }

        Mesh _last = Split(_source).Last();

        Assert.Less(_last.vertexCount, _source.vertexCount);
        Assert.AreEqual(_last.vertexCount, _last.triangles.Distinct().Count(), "안 쓰는 점은 없어야 한다");
        for (int i = 0; i < _last.vertexCount; i++)
        {
            Assert.IsTrue(_known.Contains((_last.vertices[i], _last.normals[i], _last.uv[i])), $"{i}번 점이 원본에 없다");
        }
    }

    [Test]
    public void Split_MeshWithoutLods_GivesOnlyItself()
    {
        Mesh _source = CreateBumpyGrid(0);

        CollectionAssert.AreEqual(new[] { _source }, Split(_source));
    }

    [Test]
    public void Split_UnreadableMesh_GivesOnlyItself()
    {
        Mesh _source = CreateBumpyGrid(3);
        _source.UploadMeshData(true);

        CollectionAssert.AreEqual(new[] { _source }, Split(_source));
    }

    // 튀는 나무를 단순하게 그리려면 나무 모델의 Read/Write가 켜져 있어야 한다(꺼지면 스킬마다 수백만 삼각형을 그린다).
    [Test]
    public void ForestTrees_AreReadableAndHaveLods()
    {
        foreach (string _guid in AssetDatabase.FindAssets("t:StageData", new[] { "Assets/_Project/Data" }))
        {
            string _path = AssetDatabase.GUIDToAssetPath(_guid);
            foreach (string _model in AssetDatabase.GetDependencies(_path, true).Where(_file => _file.EndsWith(".fbx") && _file.Contains("/Trees/")))
            {
                foreach (Mesh _mesh in AssetDatabase.LoadAllAssetsAtPath(_model).OfType<Mesh>())
                {
                    Assert.IsTrue(_mesh.isReadable, $"{_model}: Read/Write를 켜야 한다");
                    Assert.Greater(_mesh.lodCount, 1, $"{_model}: Generate Mesh LODs를 켜야 한다");
                }
            }
        }
    }

    private Mesh[] Split(Mesh _source)
    {
        Mesh[] _parts = MeshLodSplitter.Split(_source);
        _created.AddRange(_parts.Where(_part => _part != _source));
        return _parts;
    }

    private Mesh CreateBumpyGrid(int _lodCount)
    {
        const int SIZE = 24;
        var _vertices = new List<Vector3>();
        var _uvs = new List<Vector2>();
        var _triangles = new List<int>();
        for (int y = 0; y <= SIZE; y++)
        {
            for (int x = 0; x <= SIZE; x++)
            {
                _vertices.Add(new Vector3(x, Mathf.Sin(x * 0.7f) * Mathf.Cos(y * 0.5f), y));
                _uvs.Add(new Vector2(x, y) / SIZE);
                if (x < SIZE && y < SIZE)
                {
                    int _at = y * (SIZE + 1) + x;
                    _triangles.AddRange(new[] { _at, _at + SIZE + 1, _at + 1, _at + 1, _at + SIZE + 1, _at + SIZE + 2 });
                }
            }
        }

        var _mesh = new Mesh { name = "Bumpy" };
        _mesh.SetVertices(_vertices);
        _mesh.SetUVs(0, _uvs);
        _mesh.SetTriangles(_triangles, 0);
        _mesh.RecalculateNormals();
        if (_lodCount > 0)
        {
            MeshLodUtility.GenerateMeshLods(_mesh, _lodCount);
        }

        _created.Add(_mesh);
        return _mesh;
    }
}
