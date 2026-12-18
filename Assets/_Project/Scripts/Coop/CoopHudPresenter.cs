using System;
using R3;
using VContainer.Unity;

// 협동 HUD와 데이터를 잇는다. 팀 돈, 내 가방, 내 플레이어가 분쇄기 범위에 있는지를 뷰에 전한다.
// 내 플레이어가 없는 동안(접속 전, 나간 뒤)은 HUD를 숨기고 안내도 끈다. 참가 코드는 LeavePresenter가 ESC 화면에 전한다.
public sealed class CoopHudPresenter : IStartable, IDisposable
{
    private readonly ICoopHudView _view;
    private readonly ITeamMoney _teamMoney;
    private readonly ILocalPlayer _localPlayer;
    private readonly IGrindZone _grindZone;
    private readonly IStatService _stats;
    private readonly CompositeDisposable _disposables = new();

    public CoopHudPresenter(ICoopHudView _view, ITeamMoney _teamMoney, ILocalPlayer _localPlayer, IGrindZone _grindZone, IStatService _stats)
    {
        this._view = _view;
        this._teamMoney = _teamMoney;
        this._localPlayer = _localPlayer;
        this._grindZone = _grindZone;
        this._stats = _stats;
    }

    public void Start()
    {
        _view.SetVisible(false);
        _view.SetGrindPrompt(false);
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
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
