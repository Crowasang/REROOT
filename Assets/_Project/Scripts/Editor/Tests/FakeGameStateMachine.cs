using System;
using System.Collections.Generic;
using R3;

// 단계 전환 요청만 기록한다.
internal sealed class FakeGameStateMachine : IGameStateMachine
{
    public readonly List<Type> Requested = new();
    private readonly ReactiveProperty<IGameState> _current = new(null);

    public ReadOnlyReactiveProperty<IGameState> Current => _current;

    public void ChangeState<TState>() where TState : IGameState
    {
        Requested.Add(typeof(TState));
    }
}
