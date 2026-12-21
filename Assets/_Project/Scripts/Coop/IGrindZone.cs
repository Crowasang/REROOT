using R3;
using Unity.Netcode;
using UnityEngine;

// 가운데 분쇄기. 내 플레이어가 범위 안인지(HUD 안내), 안에 든 목재 양(앞면 숫자·더미)을 알리고,
// 서버의 다른 기능(일꾼·순간이동·회수)이 목재를 넣거나 비울 수 있게 한다.
public interface IGrindZone
{
    ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange { get; }

    /// <summary>모든 화면용. 분쇄기 안에서 갈리기를 기다리는 목재 양</summary>
    ReadOnlyReactiveProperty<int> StoredView { get; }

    /// <summary>모든 화면용. 지금까지 넣은 목재 총량(줄지 않는다). 넣기 소리·튜토리얼은 이게 늘 때 반응한다.
    /// 갈기가 넣기보다 빠르면 StoredView는 안 늘기 때문이다.</summary>
    ReadOnlyReactiveProperty<long> FedTotalView { get; }


    /// <summary>드론이 목재를 내려놓는 위치(투입구 위)</summary>
    Vector3 DropPoint { get; }

    /// <summary>서버 전용. 지금 더 넣을 수 있는 양(투입구에 제한이 없어 서버가 돌면 int.MaxValue)</summary>
    int ServerFreeSpace { get; }

    /// <summary>서버 전용. 목재를 넣고 실제로 들어간 양을 돌려준다(넘친 양은 넣은 쪽에 남겨야 한다).</summary>
    int ServerAdd(int _amount);
    /// <summary>서버 전용. 플레이어가 아닌 넣는 쪽(일꾼)이 가방에서 이미 뺀 양을 넣는다. 플레이어 E 넣기처럼 통나무가 날아가 닿은 뒤 투입구에 들어간다.</summary>
    void ServerFeed(NetworkObject _source, int _amount);

    /// <summary>서버 전용. 세이브에 남길 안에 든 목재 양. 서버가 돌지 않으면(되살리기 전·끝난 뒤) null.</summary>
    int? ServerSavedStored { get; }

    /// <summary>서버 전용. 안에 든 목재를 모두 버린다(판 초기화용).</summary>
    void ServerClear();
}
