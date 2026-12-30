using System.IO;
using System.Text;
using System.Threading;

// 세이브 파일 하나를 안전하게 쓴다. 저장이 겹치면(자동 저장 도중 게임을 끔) 하나씩 쓰고, 먼저 모은 값이 늦게 도착하면 버린다.
public sealed class SaveFileWriter
{
    private readonly string _path;
    private readonly string _tempPath;
    private readonly object _gate = new();
    private int _lastOrder;
    private int _writtenOrder;

    public SaveFileWriter(string _path)
    {
        this._path = _path;
        _tempPath = _path + ".tmp";
    }

    /// <summary>값을 모을 때 받는 순번. 큰 쪽이 최신이다.</summary>
    public int NextOrder() => Interlocked.Increment(ref _lastOrder);

    /// <summary>임시 파일에 다 쓴 뒤 바꿔 끼운다. 쓰는 도중 꺼져도 기존 세이브는 멀쩡하다.</summary>
    public void Write(int _order, string _json)
    {
        lock (_gate)
        {
            if (_order <= _writtenOrder)
            {
                return;
            }

            File.WriteAllText(_tempPath, _json, Encoding.UTF8);
            if (File.Exists(_path))
            {
                File.Replace(_tempPath, _path, null);
            }
            else
            {
                File.Move(_tempPath, _path);
            }

            _writtenOrder = _order;
        }
    }
}
