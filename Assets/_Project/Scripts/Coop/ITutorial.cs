using System.Collections.Generic;
using R3;

// 팀 튜토리얼(씬 NetworkObject TutorialSync). 서버가 세고 단계·진행을 모두에게 나눈다. 늦게 들어온 사람도 지금 단계부터 본다.
public interface ITutorial
{
    IReadOnlyList<TutorialStep> Steps { get; }

    /// <summary>지금 단계 번호(0부터). Steps.Count와 같으면 다 끝남.</summary>
    ReadOnlyReactiveProperty<int> StepIndex { get; }

    /// <summary>지금 단계에서 센 양</summary>
    ReadOnlyReactiveProperty<int> Progress { get; }

    /// <summary>호스트가 세이브에서 진행을 되살린 뒤 true(그 전에는 저장하지 않는다).</summary>
    bool IsRestored { get; }

    /// <summary>모든 화면. 한 단계를 끝내 팀 돈을 받았을 때 그 보상.</summary>
    Observable<long> OnRewarded { get; }
}
