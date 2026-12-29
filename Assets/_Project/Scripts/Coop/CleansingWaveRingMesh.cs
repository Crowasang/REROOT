using UnityEngine;

// 정화의 물결 고리 메시(반지름 1). 땅에 깔린 띠(안쪽으로 갈수록 투명)와 바깥 둘레를 따라 선 벽(위로 갈수록 투명)이다.
// 가로·세로만 키우면 되도록 벽 높이는 실제 미터로 둔다. 투명도는 정점 색에 넣는다.
public static class CleansingWaveRingMesh
{
    /// <summary>_widthRatio: 띠 폭 ÷ 반지름(0~1), _wallHeight: 벽 높이(m)</summary>
    public static Mesh Create(float _widthRatio, float _wallHeight, int _segments)
    {
        float _inner = 1f - Mathf.Clamp01(_widthRatio);
        Color _clear = new(1f, 1f, 1f, 0f);
        var _vertices = new Vector3[(_segments + 1) * 3];
        var _colors = new Color[_vertices.Length];
        var _triangles = new int[_segments * 12];
        for (int i = 0; i <= _segments; i++)
        {
            float _angle = i * Mathf.PI * 2f / _segments;
            Vector3 _direction = new(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle));
            _vertices[i * 3] = _direction * _inner;
            _vertices[i * 3 + 1] = _direction;
            _vertices[i * 3 + 2] = _direction + Vector3.up * _wallHeight;
            _colors[i * 3] = _clear;
            _colors[i * 3 + 1] = Color.white;
            _colors[i * 3 + 2] = _clear;
        }

        for (int i = 0; i < _segments; i++)
        {
            AddQuad(_triangles, i * 12, i * 3, i * 3 + 1);
            AddQuad(_triangles, i * 12 + 6, i * 3 + 1, i * 3 + 2);
        }

        Mesh _mesh = new() { name = "CleansingWaveRing", vertices = _vertices, colors = _colors, triangles = _triangles };
        _mesh.RecalculateBounds();
        return _mesh;
    }

    // _a, _b와 다음 마디의 같은 자리(+3)로 네모 하나. 재질이 양면이라 앞뒤는 따지지 않는다.
    private static void AddQuad(int[] _triangles, int _at, int _a, int _b)
    {
        _triangles[_at] = _a;
        _triangles[_at + 1] = _b;
        _triangles[_at + 2] = _a + 3;
        _triangles[_at + 3] = _b;
        _triangles[_at + 4] = _b + 3;
        _triangles[_at + 5] = _a + 3;
    }
}
