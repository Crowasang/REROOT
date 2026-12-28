using System;
using System.Threading;

// 접속 시도 하나의 시작·취소·끝(순수). 준비(로그인·Relay 자리 받기)는 몇 초 걸리는 비동기라, 그 사이 Back을 누르면 취소하고
// 곧바로 새 시도를 할 수 있게 한다. 취소된 옛 시도가 뒤늦게 끝나도 새 시도에는 영향을 주지 않는다.
public sealed class ConnectAttempt : IDisposable
{
    private CancellationTokenSource _current;

    /// <summary>접속을 준비하는 중인지. 취소하면 바로 false.</summary>
    public bool IsRunning => _current != null;

    /// <summary>새 시도를 시작하고 그 시도의 취소 토큰을 돌려준다. 앞선 시도는 취소한다.</summary>
    public CancellationToken Begin()
    {
        Cancel();
        _current = new CancellationTokenSource();
        return _current.Token;
    }

    /// <summary>준비 중인 시도를 취소한다. 준비 중이었으면 true.</summary>
    public bool Cancel()
    {
        if (_current == null)
        {
            return false;
        }

        // 취소하면 기다리던 쪽이 그 자리에서 이어져 End를 부르므로 먼저 비워 둔다.
        CancellationTokenSource _cancelled = _current;
        _current = null;
        _cancelled.Cancel();
        _cancelled.Dispose();
        return true;
    }

    /// <summary>시도를 끝낸다. 취소되지 않은 지금 시도였으면 true(결과를 알려도 된다).</summary>
    public bool End(CancellationToken _token)
    {
        if (_current == null || _current.Token != _token)
        {
            return false;
        }

        _current.Dispose();
        _current = null;
        return true;
    }

    public void Dispose()
    {
        Cancel();
    }
}
