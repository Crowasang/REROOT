using UnityEngine;

// 목재 조각을 만들고 치우는 서버 전용 창구. 조각과 가방이 서로를 직접 알지 않고 이것만 거친다.
public interface IWoodChunkSpawner
{
    /// <summary>서버 전용. 목재 양을 WoodPerChunk 단위 조각으로 나눠 그 자리에 떨군다(튀어나가게 힘을 준다).</summary>
    void ServerSpawnWood(int _totalWood, Vector3 _position);

    /// <summary>서버 전용. 다 주운 조각을 장부에서 지우고 풀로 돌려보낸다.</summary>
    void ServerRelease(WoodChunk _chunk);

    /// <summary>서버 전용. 지금 스폰하는 조각의 목재 양을 한 번 꺼낸다. 조각이 OnNetworkSpawn에서 양을 정해 스폰 메시지에 실려 가게 한다.</summary>
    int ServerTakePendingAmount();

    /// <summary>서버 전용. 바닥의 모든 조각을 치운다(REROOT).</summary>
    void ServerClearAll();
}
