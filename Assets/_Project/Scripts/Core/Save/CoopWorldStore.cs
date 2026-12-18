using System;

// 협동 세계 기록을 세이브 파일에 넣고 빼는 ISaveable(Root). 언제 저장할지는 협동 씬의 CoopWorldSaver가 정한다.
public sealed class CoopWorldStore : ICoopWorldStore, ISaveable
{
    private CoopWorldData _world = new();
    private Func<CoopWorldData> _source;

    public CoopWorldData Snapshot => _world.Clone();

    public void SetSource(Func<CoopWorldData> _source)
    {
        this._source = _source;
    }

    public void ClearSource()
    {
        _source = null;
    }

    public bool HasProgress => _world.HasProgress;

    public void ResetWorld()
    {
        _source = null;
        _world = new CoopWorldData();
    }

    public void Load(SaveData _data)
    {
        _world = _data.CoopWorld?.Clone() ?? new CoopWorldData();
    }

    public void PullLatest()
    {
        CoopWorldData _latest = _source?.Invoke();
        if (_latest != null)
        {
            _world = _latest.Clone();
        }
    }

    public void Write(SaveData _data)
    {
        PullLatest();
        _data.CoopWorld = _world.Clone();
    }
}
