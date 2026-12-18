using System;

// 호스트 세이브의 협동 세계 기록(Root, 씬이 바뀌어도 남는다). 협동 씬의 호스트가 시작할 때 읽고,
// 세션 중에는 최신 값을 주는 함수를 걸어 둔다(저장할 때마다 그 함수로 값을 받아 쓴다).
public interface ICoopWorldStore
{
    /// <summary>마지막으로 불러오거나 저장한 세계 기록(복사본)</summary>
    CoopWorldData Snapshot { get; }

    /// <summary>세션 중 최신 값을 주는 함수. null을 돌려주면 마지막 값을 그대로 저장한다.</summary>
    void SetSource(Func<CoopWorldData> _source);

    void ClearSource();

    /// <summary>지금 최신 값을 받아 둔다(파일에는 다음 저장 때 쓰인다). 접속이 닫혀 값이 사라지기 직전에 부른다.</summary>
    void PullLatest();

    /// <summary>이어할 게 있는지(마지막으로 불러오거나 저장한 기록 기준)</summary>
    bool HasProgress { get; }

    /// <summary>세이브의 게임 칸만 비운다(언어·볼륨은 그대로). 다음 저장 때 빈 기록이 파일에 쓰인다. 타이틀의 New Game이 쓴다.</summary>
    void ResetWorld();
}
