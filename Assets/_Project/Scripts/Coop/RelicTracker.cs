using System;
using R3;

// 찾은 유물을 센다(순수, 모든 컴퓨터). 숲의 쓰러짐 이벤트로 늘리고, 숲을 깔거나 맞추면 쓰러짐 상태로 다시 센다.
public sealed class RelicTracker : IRelics, IDisposable
{
    private readonly IForest _forest;
    private readonly ReactiveProperty<int> _found = new(0);
    private readonly Subject<RelicFound> _onFound = new();
    private readonly IDisposable _subscriptions;

    public ReadOnlyReactiveProperty<int> Found => _found;
    public int Total => _forest.RelicSlots.Count;
    public Observable<RelicFound> OnFound => _onFound;

    public RelicTracker(IForest _forest)
    {
        this._forest = _forest;
        _subscriptions = Disposable.Combine(
            _forest.OnTreeFelled.Where(_hit => _forest.IsRelic(_hit.Index)).Subscribe(HandleRelicFelled),
            _forest.OnSpawned.Subscribe(_ => Recount()));
        Recount();
    }

    private void HandleRelicFelled(ForestHit _hit)
    {
        _found.Value++;
        _onFound.OnNext(new RelicFound(_hit.Index, _forest.RelicSeedsOf(_hit.Index), _hit.Position, _found.Value == 1));
    }

    private void Recount()
    {
        int _count = 0;
        foreach (int _slot in _forest.RelicSlots)
        {
            if (!_forest.IsStanding(_slot))
            {
                _count++;
            }
        }

        _found.Value = _count;
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _found.Dispose();
        _onFound.Dispose();
    }
}
