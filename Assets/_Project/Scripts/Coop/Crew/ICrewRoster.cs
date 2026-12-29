using System.Collections.Generic;

// 서버 일꾼 명단과 나무 예약. 목재 보상(WoodChunkSpawner)·뿌리 회수(WoodRecaller)·판 초기화(CoopRunSync)가 쓴다.
public interface ICrewRoster
{
    IReadOnlyList<ICrewMember> Members { get; }
    /// <summary>타격 기록 id가 지금 있는 일꾼이면 그 일꾼을 돌려준다.</summary>
    bool TryGet(ulong _attackerId, out ICrewMember _member);
    void Add(ICrewMember _member);
    void Remove(ICrewMember _member);
    /// <summary>나무를 맡는다. 이미 다른 일꾼이 맡았으면 false.</summary>
    bool TryReserve(int _treeIndex);
    void Release(int _treeIndex);
    ICollection<int> Reserved { get; }
    /// <summary>서버 전용. 모든 일꾼 가방을 비우고 예약을 지운다(판 초기화용).</summary>
    void ServerClearAll();
}
