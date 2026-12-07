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
}
