using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 강화창(트리 창) 어디서 휠을 굴려도 트리가 옆으로 움직이게 한다. 트리 영역 위에서는 ScrollRect가 먼저 받고,
// 머리말·설명처럼 트리 밖에서 굴린 휠은 창까지 올라와 여기서 같은 ScrollRect로 넘긴다(가로만 켜져 있어 세로 휠이 가로로 바뀐다).
public class UpgradeTreeWheelScroll : MonoBehaviour, IScrollHandler
{
    [SerializeField] private ScrollRect _scroll;

    /// <summary>빌더가 창을 만들 때 트리 ScrollRect를 연결한다.</summary>
    public void Bind(ScrollRect _scroll)
    {
        this._scroll = _scroll;
    }

    public void OnScroll(PointerEventData _eventData)
    {
        if (_scroll != null)
        {
            _scroll.OnScroll(_eventData);
        }
    }
}
