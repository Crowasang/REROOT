using UnityEngine;

// 서버 일꾼 명단에 오르는 일꾼 한 명(가방 포함). 실제는 CrewWorker.
public interface ICrewMember
{
    // 일꾼 순번(0부터). 타격 기록 id는 CrewIds.ToAttackerId(Slot).
    int Slot { get; }
    Vector3 Position { get; }
    // 가방에 든 목재 양.
    int WoodCount { get; }
    /// <summary>서버 전용. 용량을 넘어도 전부 담고 담은 양을 돌려준다.</summary>
    int ServerAddAll(int _amount);
    /// <summary>서버 전용. 들어 있는 양까지만 꺼내고 꺼낸 양을 돌려준다.</summary>
    int ServerTake(int _amount);
}
