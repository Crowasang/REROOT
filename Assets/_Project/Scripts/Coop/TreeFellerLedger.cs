using System.Collections.Generic;

// 나무 번호별로 마지막에 친 사람(클라이언트 id)과 정화의 물결로 쳤는지를 기억한다(서버 전용, 순수 계산).
// 쓰러짐 알림은 무너지는 연출이 끝난 뒤에 오므로, 칠 때 적어 두었다가 쓰러지면 꺼내 그 사람 가방에 목재를 넣는다.
public sealed class TreeFellerLedger
{
    private readonly Dictionary<int, (ulong ClientId, bool IsWave)> _lastHitters = new();

    /// <summary>이 나무를 _clientId가 쳤다고 적는다(앞 기록은 덮어쓴다). _isWave = 정화의 물결로 쳤는지.</summary>
    public void Record(int _treeIndex, ulong _clientId, bool _isWave = false)
    {
        _lastHitters[_treeIndex] = (_clientId, _isWave);
    }

    /// <summary>마지막에 친 사람을 꺼내고 기록을 지운다. 기록이 없으면 false.</summary>
    public bool TryTake(int _treeIndex, out ulong _clientId, out bool _isWave)
    {
        bool _isFound = _lastHitters.Remove(_treeIndex, out (ulong ClientId, bool IsWave) _last);
        _clientId = _last.ClientId;
        _isWave = _last.IsWave;
        return _isFound;
    }

    public void Clear()
    {
        _lastHitters.Clear();
    }
}
