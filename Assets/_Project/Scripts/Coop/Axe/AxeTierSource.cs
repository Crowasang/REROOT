using System;
using R3;

// AxeTier 스탯이 바뀔 때마다(구매·REROOT 초기화·접속 때 레벨 불러오기) 도끼 모델 번호를 다시 계산한다.
public sealed class AxeTierSource : IAxeTier, IDisposable
{
    private readonly ReactiveProperty<int> _index = new();
    private readonly IDisposable _subscription;

    public AxeTierSource(IStatService _stats, AxeSkinSettings _settings)
    {
        _index.Value = Compute(_stats, _settings);
        _subscription = _stats.OnChanged.Subscribe(_ => _index.Value = Compute(_stats, _settings));
    }

    public ReadOnlyReactiveProperty<int> Index => _index;

    public void Dispose()
    {
        _subscription.Dispose();
        _index.Dispose();
    }

    private static int Compute(IStatService _stats, AxeSkinSettings _settings)
    {
        return AxeTierMath.ToIndex(_stats.Evaluate(StatType.AxeTier, 0f), _settings.Skins.Count);
    }
}
