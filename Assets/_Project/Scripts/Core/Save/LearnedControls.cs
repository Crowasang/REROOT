using System;
using R3;

// 익힌 조작 기록(Root). 저장은 세이브 시스템이 한다.
public sealed class LearnedControls : ILearnedControls, ISaveable, IDisposable
{
    private readonly ReactiveProperty<bool> _hasMoved = new(false);
    private readonly ReactiveProperty<bool> _hasSwung = new(false);
    private readonly ReactiveProperty<bool> _hasOpenedMap = new(false);

    public ReadOnlyReactiveProperty<bool> HasMoved => _hasMoved;
    public ReadOnlyReactiveProperty<bool> HasSwung => _hasSwung;
    public ReadOnlyReactiveProperty<bool> HasOpenedMap => _hasOpenedMap;

    public bool HasSeenMapHint { get; private set; }

    public void MarkMoved()
    {
        _hasMoved.Value = true;
    }

    public void MarkSwung()
    {
        _hasSwung.Value = true;
    }

    public void MarkMapOpened()
    {
        _hasOpenedMap.Value = true;
    }

    public void MarkMapHintSeen()
    {
        HasSeenMapHint = true;
    }

    public void Reset()
    {
        _hasMoved.Value = false;
        _hasSwung.Value = false;
        _hasOpenedMap.Value = false;
        HasSeenMapHint = false;
    }

    public void Load(SaveData _data)
    {
        _hasMoved.Value = _data.HasMoved;
        _hasSwung.Value = _data.HasSwung;
        _hasOpenedMap.Value = _data.HasOpenedMap;
        HasSeenMapHint = _data.HasSeenMapHint;
    }

    public void Write(SaveData _data)
    {
        _data.HasMoved = _hasMoved.Value;
        _data.HasSwung = _hasSwung.Value;
        _data.HasOpenedMap = _hasOpenedMap.Value;
        _data.HasSeenMapHint = HasSeenMapHint;
    }

    public void Dispose()
    {
        _hasMoved.Dispose();
        _hasSwung.Dispose();
        _hasOpenedMap.Dispose();
    }
}
