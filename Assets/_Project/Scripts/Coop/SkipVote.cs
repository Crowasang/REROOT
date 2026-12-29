using System.Collections.Generic;

// 크레딧 건너뛰기 표(순수, 서버가 씀). 낸 사람 id를 모으고, 지금 접속한 사람 기준으로 센다.
// 나간 사람의 표는 세지 않으므로 누가 나가도 남은 사람이 모두 냈으면 바로 끝난다.
public sealed class SkipVote
{
    private readonly HashSet<ulong> _voters = new();

    public void Add(ulong _clientId)
    {
        _voters.Add(_clientId);
    }

    public void Clear()
    {
        _voters.Clear();
    }

    /// <summary>접속한 사람 중 표를 낸 수</summary>
    public int Count(IReadOnlyCollection<ulong> _connected)
    {
        int _count = 0;
        foreach (ulong _id in _connected)
        {
            if (_voters.Contains(_id))
            {
                _count++;
            }
        }

        return _count;
    }

    /// <summary>접속한 사람이 한 명 이상이고 모두 표를 냈는지</summary>
    public bool AllVoted(IReadOnlyCollection<ulong> _connected)
    {
        return _connected.Count > 0 && Count(_connected) == _connected.Count;
    }
}
