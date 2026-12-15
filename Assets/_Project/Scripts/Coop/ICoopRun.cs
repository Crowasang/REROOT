using R3;

// 협동 판 흐름(REROOT). 모든 컴퓨터가 같은 값을 보고, REROOT·다음 판 시작은 호스트만 요청할 수 있다.
public interface ICoopRun
{
    ReadOnlyReactiveProperty<CoopRunState> State { get; }

    ReadOnlyReactiveProperty<int> PrestigeCount { get; }

    /// <summary>이번 판에 벤 나무 수(호스트 세이브에 저장한다)</summary>
    ReadOnlyReactiveProperty<int> TreesFelled { get; }

    /// <summary>다음 REROOT 비용(돈)</summary>
    ReadOnlyReactiveProperty<long> RerootCost { get; }

    /// <summary>지금 REROOT하면 받을 씨앗(이번 판에 벤 나무 수 / 나무당 씨앗)</summary>
    ReadOnlyReactiveProperty<int> SeedsPreview { get; }

    /// <summary>마지막 REROOT로 받은 씨앗(REROOT 화면 표시용)</summary>
    ReadOnlyReactiveProperty<int> LastSeedsGained { get; }

    /// <summary>환생 스킬(씨앗 강화)을 모두 사서 REROOT가 막힌 마지막 숲인지</summary>
    ReadOnlyReactiveProperty<bool> IsFinalForest { get; }
    /// <summary>엔딩까지 걸린 플레이 시간(초). 엔딩 전에는 0</summary>
    ReadOnlyReactiveProperty<double> EndingPlaySeconds { get; }
    /// <summary>심기 연출에서 씨앗을 심는 사람(마지막에 세계수를 친 사람)</summary>
    ReadOnlyReactiveProperty<ulong> PlanterClientId { get; }
    /// <summary>심기 연출을 시작한 서버 시각(초, NetworkManager.ServerTime). 모두 이 시각 기준으로 같은 장면을 재생한다</summary>
    ReadOnlyReactiveProperty<double> PlantStartTime { get; }
    /// <summary>호스트만 정확하다: 지금까지 플레이 시간(초, 세이브에 쌓는 값)</summary>
    double CurrentPlaySeconds { get; }
    /// <summary>내가 방을 연 호스트인지(REROOT·Start 버튼은 호스트에게만 보인다)</summary>
    bool IsHost { get; }

    /// <summary>호스트만. 돈을 내고 REROOT한다(서버가 다시 검사한다).</summary>
    void RequestReroot();

    /// <summary>호스트만. REROOT 화면에서 다음 판을 시작한다.</summary>
    void RequestStartRun();
}
