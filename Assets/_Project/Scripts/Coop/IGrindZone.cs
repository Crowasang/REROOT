using R3;
using UnityEngine;

// 가운데 분쇄기. 내 플레이어가 범위 안인지(HUD 안내), 안에 든 목재 양(앞면 숫자·더미)을 알리고,
// 서버의 다른 기능(드론·순간이동·REROOT)이 목재를 넣거나 비울 수 있게 한다.
public interface IGrindZone
{
    ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange { get; }

    /// <summary>모든 화면용. 분쇄기 안에서 갈리기를 기다리는 목재 양</summary>
    ReadOnlyReactiveProperty<int> StoredView { get; }

    /// <summary>모든 화면용. 분쇄기에 한 번에 담기는 목재 양</summary>
    ReadOnlyReactiveProperty<int> CapacityView { get; }

    /// <summary>드론이 목재를 내려놓는 위치(투입구 위)</summary>
    Vector3 DropPoint { get; }

    /// <summary>서버 전용. 지금 더 넣을 수 있는 양</summary>
    int ServerFreeSpace { get; }

    /// <summary>서버 전용. 목재를 넣고 실제로 들어간 양을 돌려준다(넘친 양은 넣은 쪽에 남겨야 한다).</summary>
    int ServerAdd(int _amount);

    /// <summary>서버 전용. 안에 든 목재를 모두 버린다(REROOT).</summary>
    void ServerClear();
}
