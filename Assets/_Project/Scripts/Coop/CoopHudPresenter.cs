using System;
using R3;
using Unity.Netcode;
using VContainer.Unity;

// 협동 HUD와 데이터를 잇는다. 팀 돈, 내 가방, 내 플레이어가 분쇄기 범위에 있는지를 뷰에 전한다.
// 내 플레이어가 없는 동안(접속 전, 나간 뒤)은 HUD를 숨기고 안내도 끈다. 참가 코드는 LeavePresenter가 ESC 화면에 전한다.
public sealed class CoopHudPresenter : IStartable, IDisposable
{
    private readonly ICoopHudView _view;
    private readonly ITeamMoney _teamMoney;
    private readonly ILocalPlayer _localPlayer;
    private readonly IGrindZone _grindZone;
    private readonly NetworkManager _networkManager;
    private readonly IStatService _stats;
    private readonly CompositeDisposable _disposables = new();

    // 순간이동 남은 초를 다시 세는 간격
    private const double WARP_REFRESH_SECONDS = 0.25d;

    public CoopHudPresenter(ICoopHudView _view, ITeamMoney _teamMoney, ILocalPlayer _localPlayer, IGrindZone _grindZone, NetworkManager _networkManager, IStatService _stats)
    {
        this._view = _view;
        this._teamMoney = _teamMoney;
        this._localPlayer = _localPlayer;
        this._grindZone = _grindZone;
        this._networkManager = _networkManager;
        this._stats = _stats;
    }

    public void Start()
    {
        _view.SetVisible(false);
        _view.SetGrindPrompt(false);
        _view.SetWarp(false, 0);
        _view.SetBackpack(0, 0);

        _teamMoney.Money.Subscribe(_view.SetMoney).AddTo(_disposables);

        // 내 플레이어가 바뀔 때마다 그 플레이어의 가방을 따라간다(없으면 0/0).
        _localPlayer.Player
            .Select(_player => _player == null
                ? Observable.Return((0, 0))
                : _player.Backpack.CountView.CombineLatest(_player.Backpack.CapacityView, (_count, _capacity) => (_count, _capacity)))
            .Switch()
            .Subscribe(_bag => _view.SetBackpack(_bag.Item1, _bag.Item2))
            .AddTo(_disposables);

        _localPlayer.Player.Subscribe(_player => _view.SetVisible(_player != null)).AddTo(_disposables);

        // 가방이 가득 찬 채 휘두르면 서버가 타격을 무시하므로, 화면 가운데에 이유를 잠깐 띄운다.
        _localPlayer.Player
            .Select(_player => _player == null || _player.Attack == null
                ? Observable.Empty<Unit>()
                : _player.Attack.OnSwing.Where(_ => !_player.IsInPlainZone && FinalSweep.BlocksSwing(_player.Backpack.IsFull, _stats.Evaluate(StatType.WoodToGrinder, 0f))))
            .Switch()
            .Subscribe(_ => _view.ShowBagFullNotice())
            .AddTo(_disposables);

        _localPlayer.Player
            .Select(_player => _player == null
                ? Observable.Return(false)
                : _grindZone.IsLocalPlayerInRange.AsObservable())
            .Switch()
            .Subscribe(_view.SetGrindPrompt)
            .AddTo(_disposables);

        // 목재 순간이동: 열렸을 때만 보이고, 남은 초는 0.25초마다 서버 시각으로 다시 센다.
        _localPlayer.Player
            .Select(_player => _player == null || _player.Warp == null
                ? Observable.Return((false, 0d))
                : _player.Warp.IsUnlockedView.CombineLatest(_player.Warp.ReadyAtView, (_unlocked, _readyAt) => (_unlocked, _readyAt)))
            .Switch()
            .Select(_warp => _warp.Item1
                ? Observable.Interval(TimeSpan.FromSeconds(WARP_REFRESH_SECONDS)).Prepend(Unit.Default).Select(_ => (true, SecondsLeft(_warp.Item2)))
                : Observable.Return((false, 0)))
            .Switch()
            .DistinctUntilChanged()
            .Subscribe(_warp => _view.SetWarp(_warp.Item1, _warp.Item2))
            .AddTo(_disposables);
    }

    private int SecondsLeft(double _readyAt)
    {
        if (_networkManager == null || !_networkManager.IsListening)
        {
            return 0;
        }

        return Math.Max(0, (int)Math.Ceiling(_readyAt - _networkManager.ServerTime.Time));
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
