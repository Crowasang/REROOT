using System;
using R3;

// 익힌 조작 기록(Root). 저장은 세이브 시스템이 한다.
public sealed class LearnedControls : ILearnedControls, ISaveable, IDisposable
{
    private readonly ReactiveProperty<bool> _hasMoved = new(false);
    private readonly ReactiveProperty<bool> _hasSwung = new(false);

    public ReadOnlyReactiveProperty<bool> HasMoved => _hasMoved;
    public ReadOnlyReactiveProperty<bool> HasSwung => _hasSwung;

    public void MarkMoved()
    {
        _hasMoved.Value = true;
    }

    public void MarkSwung()
    {
        _hasSwung.Value = true;
    }

    public void Reset()
    {
        _hasMoved.Value = false;
        _hasSwung.Value = false;
    }

    public void Load(SaveData _data)
    {
        _hasMoved.Value = _data.HasMoved;
        _hasSwung.Value = _data.HasSwung;
    }

    public void Write(SaveData _data)
    {
        _data.HasMoved = _hasMoved.Value;
        _data.HasSwung = _hasSwung.Value;
    }

    public void Dispose()
    {
        _hasMoved.Dispose();
        _hasSwung.Dispose();
    }
}
