using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 엔딩 창과 판 흐름을 잇는다. 이번 세션에 판 상태가 베는 중 → 엔딩으로 바뀔 때만 모두에게 연다
// (엔딩을 본 세이브로 다시 열면 창 없이 빈 숲에서 이어 한다). 걸린 시간은 늦게 도착해도 다시 그린다.
// 계속하기는 창만 닫고, 타이틀로는 나가기 메뉴와 같은 흐름(호스트는 저장 후 끊기)이다.
public sealed class EndingPresenter : IStartable, IDisposable
{
    private readonly IEndingView _view;
    private readonly ICoopRun _run;
    private readonly ICoopCursor _cursor;
    private readonly IConnectionService _connection;
    private readonly ISaveService _save;
    private readonly CompositeDisposable _disposables = new();
    private bool _isShown;

    public EndingPresenter(IEndingView _view, ICoopRun _run, ICoopCursor _cursor, IConnectionService _connection, ISaveService _save)
    {
        this._view = _view;
        this._run = _run;
        this._cursor = _cursor;
        this._connection = _connection;
        this._save = _save;
    }

    public void Start()
    {
        _view.Hide();
        _run.State
            .Pairwise()
            .Where(_pair => _pair.Previous == CoopRunState.Planting && _pair.Current == CoopRunState.Ended)
            .Subscribe(_ => Show())
            .AddTo(_disposables);
        _run.EndingPlaySeconds.Subscribe(_ => RefreshIfShown()).AddTo(_disposables);
        _view.OnContinueClicked.Subscribe(_ => Close(true)).AddTo(_disposables);
        _view.OnTitleClicked.Subscribe(_ => LeaveToTitle()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void Show()
    {
        _isShown = true;
        _view.Show();
        RefreshIfShown();
        _cursor.OpenWindow();
    }

    private void RefreshIfShown()
    {
        if (_isShown)
        {
            _view.SetStats(_run.EndingPlaySeconds.CurrentValue, _run.PrestigeCount.CurrentValue);
        }
    }

    private void Close(bool _relock)
    {
        if (!_isShown)
        {
            return;
        }

        _isShown = false;
        _view.Hide();
        _cursor.CloseWindow(_relock);
    }

    private void LeaveToTitle()
    {
        Close(false);
        // 호스트 세이브: 끊기 전에 저장한다(LeavePresenter와 같은 순서).
        if (_connection.IsHost)
        {
            _save.SaveAsync().Forget();
        }

        _connection.Shutdown();
    }
}
