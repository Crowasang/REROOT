using R3;

// 엔딩 크레딧 건너뛰기 표(씬 NetworkObject CreditsSkipSync). 모두 같은 숫자를 본다.
public interface ICreditsSkip
{
    /// <summary>지금 접속한 사람 중 표를 낸 수</summary>
    ReadOnlyReactiveProperty<int> Votes { get; }

    /// <summary>지금 접속한 사람 수</summary>
    ReadOnlyReactiveProperty<int> Players { get; }

    /// <summary>서버에서만 의미 있음: 접속한 사람이 모두 표를 냈는지</summary>
    bool IsAllVoted { get; }

    /// <summary>내 표를 서버로 보낸다(아무 컴퓨터나). 이미 냈으면 그대로.</summary>
    void RequestSkip();

    /// <summary>서버 전용. 표를 비운다(크레딧이 끝나거나 연출을 새로 시작할 때).</summary>
    void ServerReset();
}
