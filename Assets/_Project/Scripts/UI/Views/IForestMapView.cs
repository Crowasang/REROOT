using System.Collections.Generic;
using R3;
using UnityEngine;

// 숲 지도 창(M). 받은 그림·숫자·표시를 보여 주고 입력을 알리기만 한다. 표시 위치는 모두 보이는 부분 안 0~1 좌표(x 동쪽, y 북쪽).
public interface IForestMapView
{
    // M: 열려 있으면 닫고, 닫혀 있으면 연다(무엇을 할지는 발표자가 정한다).
    Observable<Unit> OnToggleRequested { get; }

    // ESC
    Observable<Unit> OnCancelRequested { get; }

    // 마우스 휠: 위(확대) +1, 아래(축소) -1. 창이 열려 있을 때만.
    Observable<int> OnZoomRequested { get; }

    void Show();

    void Hide();

    void SetMap(Texture2D _map);

    // 지도 그림에서 보여 줄 부분(0~1 지도 좌표)
    void SetView(Rect _view);

    void SetStats(float _felledPercent, int _treesLeft);

    // _meYaw: 지도 화살표 회전(ForestMapCoords.YawToMap)
    void SetMarkers(Vector2 _grinder, Vector2 _worldTree, Vector2 _me, float _meYaw, IReadOnlyList<Vector2> _others, IReadOnlyList<Vector2> _relics);
}
