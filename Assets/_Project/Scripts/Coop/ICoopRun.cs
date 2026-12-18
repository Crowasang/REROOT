using R3;

// 협동 판 흐름(벤 나무 수·다 벴음·심기 연출·엔딩). 모든 컴퓨터가 같은 값을 본다.
public interface ICoopRun
{
    ReadOnlyReactiveProperty<CoopRunState> State { get; }

    /// <summary>벤 나무 수(호스트 세이브에 저장한다)</summary>
    ReadOnlyReactiveProperty<int> TreesFelled { get; }

    /// <summary>엔딩까지 걸린 플레이 시간(초). 엔딩 전에는 0</summary>
    ReadOnlyReactiveProperty<double> EndingPlaySeconds { get; }
    /// <summary>심기 연출에서 씨앗을 심는 사람(마지막에 세계수를 친 사람)</summary>
    ReadOnlyReactiveProperty<ulong> PlanterClientId { get; }
    /// <summary>심기 연출을 시작한 서버 시각(초, NetworkManager.ServerTime). 모두 이 시각 기준으로 같은 장면을 재생한다</summary>
    ReadOnlyReactiveProperty<double> PlantStartTime { get; }
    /// <summary>호스트만 정확하다: 지금까지 플레이 시간(초, 세이브에 쌓는 값)</summary>
    double CurrentPlaySeconds { get; }
    /// <summary>내가 방을 연 호스트인지</summary>
    bool IsHost { get; }
}
