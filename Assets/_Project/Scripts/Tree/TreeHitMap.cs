using UnityEngine;

// 맞은 나무 지도의 칸 계산(순수). 숲 격자는 한 칸에 한 그루뿐이라, 나무 자리의 칸을 텍스처 픽셀 하나에 짝짓는다.
// 텍스처는 숲보다 훨씬 작고 돌려 쓴다(SIZE칸마다 같은 픽셀). 보이는 거리보다 넓어서 화면 안에서는 겹치지 않는다.
// 같은 식을 셰이더(PurifyHitReaction.hlsl)도 쓴다.
public static class TreeHitMap
{
    /// <summary>한 변 픽셀 수(2의 거듭제곱). 간격 2.5m면 320m마다 되풀이된다.</summary>
    public const int SIZE = 128;

    /// <summary>나무 밑동 자리가 쓰는 픽셀 번호(행 우선).</summary>
    public static int PixelOf(Vector3 _position, float _spacing)
    {
        int _x = Mathf.FloorToInt(_position.x / _spacing + 0.5f) & (SIZE - 1);
        int _z = Mathf.FloorToInt(_position.z / _spacing + 0.5f) & (SIZE - 1);
        return _z * SIZE + _x;
    }
}
