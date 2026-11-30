using System;
using R3;

// 세션 결과를 보여주는 단계. 계속하기를 누르면 강화 화면으로 간다.
public sealed class ResultState : IGameState
{
    private readonly ISessionService _session;
    private readonly ISessionEndView _view;
    private IDisposable _subscription;

    public ResultState(ISessionService _session, ISessionEndView _view)
    {
        this._session = _session;
        this._view = _view;
    }

    public void Enter(IGameStateMachine _owner)
    {
        _view.Show(_session.LastResult);
        _subscription = _view.OnContinue.Take(1).Subscribe(_ => _owner.ChangeState<UpgradeState>());
    }

    public void Exit()
    {
        _subscription?.Dispose();
        _subscription = null;
        _view.Hide();
    }
}
