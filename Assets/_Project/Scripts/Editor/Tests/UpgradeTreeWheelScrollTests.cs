using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 강화창 어디서든 휠을 굴리면 트리가 옆으로 움직인다(트리 밖 머리말·설명 위에서도).
public class UpgradeTreeWheelScrollTests
{
    private GameObject _window;

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_window);
    }

    [Test]
    public void OnScroll_Wheel_MovesTreeSideways()
    {
        _window = new GameObject("Window", typeof(RectTransform));
        var _viewport = new GameObject("Viewport", typeof(RectTransform));
        _viewport.transform.SetParent(_window.transform, false);
        var _viewRect = (RectTransform)_viewport.transform;
        _viewRect.sizeDelta = new Vector2(100f, 100f);
        var _content = new GameObject("Content", typeof(RectTransform));
        _content.transform.SetParent(_viewport.transform, false);
        var _contentRect = (RectTransform)_content.transform;
        _contentRect.anchorMin = _contentRect.anchorMax = _contentRect.pivot = new Vector2(0f, 0.5f);
        _contentRect.sizeDelta = new Vector2(1000f, 100f);

        ScrollRect _scroll = _viewport.AddComponent<ScrollRect>();
        _scroll.viewport = _viewRect;
        _scroll.content = _contentRect;
        _scroll.vertical = false;
        _scroll.movementType = ScrollRect.MovementType.Unrestricted;
        _scroll.scrollSensitivity = 10f;

        UpgradeTreeWheelScroll _wheel = _window.AddComponent<UpgradeTreeWheelScroll>();
        _wheel.Bind(_scroll);

        var _event = new PointerEventData(null) { scrollDelta = new Vector2(0f, -1f) };
        _wheel.OnScroll(_event);

        Assert.AreNotEqual(0f, _contentRect.anchoredPosition.x);
    }

    // 빌더가 만든 트리 칸: 휠을 내리면(아래로 굴림) 트리가 왼쪽으로 가서 오른쪽 갈래가 보인다.
    [Test]
    public void BuiltTreeArea_WheelDown_ShowsRightSide()
    {
        _window = new GameObject("Window", typeof(RectTransform));
        ((RectTransform)_window.transform).sizeDelta = new Vector2(400f, 300f);
        ScrollRect _scroll = CoopUpgradePanelBuilder.CreateTreeArea(_window.transform, 0f, 0f, 0f, 0f, out RectTransform _contentRect);
        _scroll.movementType = ScrollRect.MovementType.Unrestricted;
        _contentRect.sizeDelta = new Vector2(2000f, 300f);

        var _event = new PointerEventData(null) { scrollDelta = new Vector2(0f, -1f) };
        _window.GetComponent<UpgradeTreeWheelScroll>().OnScroll(_event);

        Assert.Less(_contentRect.anchoredPosition.x, 0f);
    }
}
