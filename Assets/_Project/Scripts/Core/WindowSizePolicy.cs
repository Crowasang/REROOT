using UnityEngine;

// 창 모드로 바꿀 때의 창 크기(순수): 모니터의 4분의 3 안에 들어가는 16:9.
public static class WindowSizePolicy
{
    private const float SHARE = 0.75f;
    private const float ASPECT = 16f / 9f;

    public static Vector2Int Size(int _displayWidth, int _displayHeight)
    {
        float _width = Mathf.Min(_displayWidth * SHARE, _displayHeight * SHARE * ASPECT);
        return new Vector2Int(Mathf.FloorToInt(_width + 0.01f), Mathf.FloorToInt(_width / ASPECT + 0.01f));
    }
}
