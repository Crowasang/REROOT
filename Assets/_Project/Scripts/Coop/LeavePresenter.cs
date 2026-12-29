using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// ESC 메뉴(화면 가운데: 계속하기·설정·나가기 버튼, 참가 코드)를 잇는다. 내 플레이어가 있고 ESC로 메뉴를 열었을 때만 보인다
// (Tab 강화창이 커서를 푼 것으로는 열리지 않는다).
// 계속하기는 메뉴를 닫고 게임으로 돌아간다. 설정은 메뉴를 가리고 설정 창만 띄우며, 설정 창을 닫으면 메뉴로 돌아온다.
// 메뉴가 닫히면(ESC) 설정 창도 닫는다.
// 나가기는 접속을 끊는다(호스트는 끊기 전에 호스트 세이브를 저장한다). 호스트가 나가면 세션이 끝나 참가자는 "Host left"를 본다. 메인 화면으로 돌아가는 것은 CoopSessionFlow가 맡는다.
public sealed class LeavePresenter : IStartable, IDisposable
{
    private readonly ILeaveView _view;
    private readonly ISettingsView _settingsView;
    private readonly IConnectionService _connection;
    private readonly ILocalPlayer _localPlayer;
    private readonly ICoopCursor _cursor;
    private readonly ISaveService _save;
    private readonly ReactiveProperty<bool> _isSettingsOpen = new(false);
    private readonly CompositeDisposable _disposables = new();

    public LeavePresenter(ILeaveView _view, ISettingsView _settingsView, IConnectionService _connection, ILocalPlayer _localPlayer, ICoopCursor _cursor, ISaveService _save)
    {
        this._view = _view;
        this._settingsView = _settingsView;
        this._connection = _connection;
        this._localPlayer = _localPlayer;
        this._cursor = _cursor;
        this._save = _save;
    }

    public void Start()
    {
        _view.SetVisible(false);

        // 참가 코드는 HUD에 늘 띄우지 않고 ESC 메뉴에서만 보인다(방송 화면에 새지 않게).
        _connection.JoinCode.Subscribe(_view.SetJoinCode).AddTo(_disposables);

        Observable<bool> _isMenuOpen = _localPlayer.Player
            .CombineLatest(_cursor.IsMenuOpen.AsObservable(), (_player, _isOpen) => _player != null && _isOpen);

        // 메뉴가 닫히면 설정 창도 닫는다(다음에 열 때는 메뉴부터).
        _isMenuOpen.Where(_isOpen => !_isOpen).Subscribe(_ => CloseSettings()).AddTo(_disposables);

        _isMenuOpen
            .CombineLatest(_isSettingsOpen, (_isOpen, _isSettings) => _isOpen && !_isSettings)
            .Subscribe(_view.SetVisible)
            .AddTo(_disposables);

        _view.OnContinueClicked.Subscribe(_ => _cursor.CloseMenu()).AddTo(_disposables);

        _view.OnSettingsClicked.Subscribe(_ =>
        {
            _settingsView.Show();
            _isSettingsOpen.Value = true;
        }).AddTo(_disposables);

        // 설정 창은 SettingsPresenter가 숨긴다. 여기서는 메뉴로 돌아오기만 한다.
        _settingsView.OnCloseClicked.Subscribe(_ => _isSettingsOpen.Value = false).AddTo(_disposables);

        _view.OnLeaveClicked.Subscribe(_ =>
        {
            // 끊기는 동안 다시 누르지 못하게 바로 숨긴다(설정을 먼저 닫아야 메뉴가 다시 켜지지 않는다).
            CloseSettings();
            _view.SetVisible(false);
            // 호스트 세이브: 끊기 전에 저장한다(끊으면 판 기록이 처음 값으로 돌아간다). 값은 SaveAsync를 부르는 순간 모은다.
            if (_connection.IsHost)
            {
                _save.SaveAsync().Forget();
            }

            _connection.Shutdown();
        }).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _isSettingsOpen.Dispose();
    }

    private void CloseSettings()
    {
        _settingsView.Hide();
        _isSettingsOpen.Value = false;
    }
}
