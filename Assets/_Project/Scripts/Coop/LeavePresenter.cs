using System;
using R3;
using VContainer.Unity;

// 나가기 버튼과 접속 서비스를 잇는다. 내 플레이어가 있고 커서가 풀렸을 때(ESC 뒤)만 버튼을 보이고, 누르면 접속을 끊는다.
// 호스트가 나가면 세션이 끝나 참가자는 "Host left"를 본다. 접속 화면으로 돌아가는 것은 ConnectPresenter가 맡는다.
public sealed class LeavePresenter : IStartable, IDisposable
{
    private readonly ILeaveView _view;
    private readonly IConnectionService _connection;
    private readonly ILocalPlayer _localPlayer;
    private readonly ICoopCursor _cursor;
    private readonly CompositeDisposable _disposables = new();

    public LeavePresenter(ILeaveView _view, IConnectionService _connection, ILocalPlayer _localPlayer, ICoopCursor _cursor)
    {
        this._view = _view;
        this._connection = _connection;
        this._localPlayer = _localPlayer;
        this._cursor = _cursor;
    }

    public void Start()
    {
        _view.SetVisible(false);

        _localPlayer.Player
            .CombineLatest(_cursor.IsLocked.AsObservable(), (_player, _isLocked) => _player != null && !_isLocked)
            .Subscribe(_view.SetVisible)
            .AddTo(_disposables);

        _view.OnLeaveClicked.Subscribe(_ =>
        {
            // 끊기는 동안 다시 누르지 못하게 바로 숨긴다.
            _view.SetVisible(false);
            _connection.Shutdown();
        }).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
