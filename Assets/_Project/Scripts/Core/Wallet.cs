using System;
using R3;

// 플레이어가 가진 재화. Root 계층에 있어 씬이 바뀌어도 유지되고, ISaveable로 저장된다.
public sealed class Wallet : IWallet, ISaveable, IDisposable
{
    private readonly ReactiveProperty<long> _wood = new(0);
    private readonly ReactiveProperty<int> _seeds = new(0);
    private readonly Subject<long> _onWoodEarned = new();

    public ReadOnlyReactiveProperty<long> Wood => _wood;
    public ReadOnlyReactiveProperty<int> Seeds => _seeds;
    public Observable<long> OnWoodEarned => _onWoodEarned;

    public void AddWood(long _amount)
    {
        if (_amount > 0)
        {
            _wood.Value += _amount;
            _onWoodEarned.OnNext(_amount);
        }
    }

    public bool TrySpendWood(long _amount)
    {
        if (_amount < 0 || _wood.Value < _amount)
        {
            return false;
        }

        _wood.Value -= _amount;
        return true;
    }

    public void ClearWood()
    {
        _wood.Value = 0;
    }

    public void AddSeeds(int _amount)
    {
        if (_amount > 0)
        {
            _seeds.Value += _amount;
        }
    }

    public bool TrySpendSeeds(int _amount)
    {
        if (_amount < 0 || _seeds.Value < _amount)
        {
            return false;
        }

        _seeds.Value -= _amount;
        return true;
    }

    public void Load(SaveData _data)
    {
        _wood.Value = Math.Max(0L, _data.Wood);
        _seeds.Value = Math.Max(0, _data.Seeds);
    }

    public void Write(SaveData _data)
    {
        _data.Wood = _wood.Value;
        _data.Seeds = _seeds.Value;
    }

    public void Dispose()
    {
        _wood.Dispose();
        _seeds.Dispose();
        _onWoodEarned.Dispose();
    }
}
