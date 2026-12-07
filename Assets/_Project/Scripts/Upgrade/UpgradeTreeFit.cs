using UnityEngine;

// 강화 트리를 보이는 칸(스크롤 영역)에 맞추는 축소 비율 계산. 빌더 메뉴가 쓴다.
// 높이는 늘 칸에 맞춘다. 너비는 _minScale까지만 줄이고, 그래도 넘치면 가로로 스크롤한다(글자가 너무 작아지지 않게).
public static class UpgradeTreeFit
{
    /// <summary>트리(_treeSize)를 칸(_viewSize)에 넣을 축소 비율. 1보다 크게 키우지 않는다.</summary>
    public static float Scale(Vector2 _treeSize, Vector2 _viewSize, float _minScale)
    {
        float _heightScale = _treeSize.y > 0f ? _viewSize.y / _treeSize.y : 1f;
        float _widthScale = _treeSize.x > 0f ? Mathf.Max(_minScale, _viewSize.x / _treeSize.x) : 1f;
        return Mathf.Min(1f, _heightScale, _widthScale);
    }

    /// <summary>줄인 뒤에도 트리가 칸보다 넓으면 true(가로 스크롤 필요).</summary>
    public static bool NeedsScroll(Vector2 _treeSize, Vector2 _viewSize, float _minScale)
    {
        return _treeSize.x * Scale(_treeSize, _viewSize, _minScale) > _viewSize.x + 0.5f;
    }
}
