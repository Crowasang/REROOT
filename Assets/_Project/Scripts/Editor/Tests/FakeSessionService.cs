using R3;

// 세션 흐름을 바깥에서 직접 켜고 끄는 가짜
internal sealed class FakeSessionService : ISessionService
{
    public readonly ReactiveProperty<bool> Active = new(false);
    public readonly Subject<Unit> Started = new();
    public readonly Subject<SessionResult> Ended = new();
    public SessionEndReason? LastEndReason;

    public ReadOnlyReactiveProperty<bool> IsActive => Active;
    public Observable<Unit> OnStarted => Started;
    public Observable<SessionResult> OnEnded => Ended;
    public SessionResult LastResult => default;

    public void StartSession() => Active.Value = true;

    public void EndSession(SessionEndReason _reason)
    {
        LastEndReason = _reason;
        Active.Value = false;
    }
}
