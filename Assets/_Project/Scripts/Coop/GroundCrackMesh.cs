using UnityEngine;

// 길을 여는 도끼가 낸 갈라진 땅 메시(코드로 한 번 만든다). 길이(z 0~1)와 폭(x -0.5~0.5)이 1이라 크기는 트랜스폼으로 준다.
// 가운데는 들쭉날쭉한 어두운 틈, 둘레는 옆으로 갈수록 투명해지는 파헤친 흙이다.
public static class GroundCrackMesh
{
    private const int COLUMNS = 5;
    private const float CORE_HALF_WIDTH = 0.1f;
    private const float JITTER = 0.09f;

    private static readonly Color SOIL_COLOR = new(0.24f, 0.16f, 0.1f, 0.65f);
    private static readonly Color CORE_COLOR = new(0.05f, 0.035f, 0.03f, 0.95f);

    /// <summary>같은 seed면 같은 모양이다.</summary>
    public static Mesh Create(int _segments, int _seed)
    {
        System.Random _random = new(_seed);
        float Roll() => (float)_random.NextDouble() * 2f - 1f;

        Vector3[] _vertices = new Vector3[(_segments + 1) * COLUMNS];
        Color[] _colors = new Color[_vertices.Length];
        int[] _triangles = new int[_segments * (COLUMNS - 1) * 6];
        Color _edge = SOIL_COLOR;
        _edge.a = 0f;
        for (int i = 0; i <= _segments; i++)
        {
            float _z = (float)i / _segments;
            // 끝으로 갈수록 틈이 가늘어진다.
            float _core = CORE_HALF_WIDTH * (1f - 0.8f * _z);
            float _center = Roll() * JITTER;
            int _row = i * COLUMNS;
            _vertices[_row] = new Vector3(-0.5f + Roll() * JITTER, 0f, _z);
            _vertices[_row + 1] = new Vector3(_center - _core, 0f, _z);
            _vertices[_row + 2] = new Vector3(_center, 0f, _z);
            _vertices[_row + 3] = new Vector3(_center + _core, 0f, _z);
            _vertices[_row + 4] = new Vector3(0.5f + Roll() * JITTER, 0f, _z);
            _colors[_row] = _edge;
            _colors[_row + 1] = SOIL_COLOR;
            _colors[_row + 2] = CORE_COLOR;
            _colors[_row + 3] = SOIL_COLOR;
            _colors[_row + 4] = _edge;
        }

        int _next = 0;
        for (int i = 0; i < _segments; i++)
        {
            for (int j = 0; j < COLUMNS - 1; j++)
            {
                int _corner = i * COLUMNS + j;
                _triangles[_next++] = _corner;
                _triangles[_next++] = _corner + COLUMNS;
                _triangles[_next++] = _corner + 1;
                _triangles[_next++] = _corner + 1;
                _triangles[_next++] = _corner + COLUMNS;
                _triangles[_next++] = _corner + COLUMNS + 1;
            }
        }

        Mesh _mesh = new() { name = "GroundCrack", vertices = _vertices, colors = _colors, triangles = _triangles };
        _mesh.RecalculateBounds();
        return _mesh;
    }
}
