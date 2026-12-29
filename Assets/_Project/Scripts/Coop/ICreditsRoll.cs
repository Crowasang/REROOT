using R3;

// 엔딩 크레딧이 올라가는 중인지(CreditsPresenter). 크레딧 음악을 고르는 데 쓴다.
public interface ICreditsRoll
{
    ReadOnlyReactiveProperty<bool> IsRolling { get; }
}
