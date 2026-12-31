using System;
using R3;
using Unity.Netcode;
using VContainer.Unity;

// 협동 HUD와 데이터를 잇는다. 팀 돈, 내 가방, 내 플레이어가 분쇄기 범위에 있는지를 뷰에 전한다.
// 내 플레이어가 없는 동안(접속 전, 나간 뒤)은 HUD를 숨기고 안내도 끈다. 참가 코드는 LeavePresenter가 ESC 화면에 전한다.
// 씨앗 심기 연출과 크레딧 동안에도 숨긴다(스킬 칸·씨앗 칸도 같은 묶음). 오른쪽 아래 가방이 크레딧 건너뛰기 글자와 겹치지 않게.
public sealed class CoopHudPresenter : IStartable, IDisposable
{
    private readonly ICoopHudView _view;
    private readonly ITeamMoney _teamMoney;
    private readonly ILocalPlayer _localPlayer;
    private readonly IGrindZone _grindZone;
    private readonly ICoopRun _run;
    private readonly IGoldenLogs _goldenLogs;
    private readonly NetworkManager _networkManager;
    private readonly CompositeDisposable _disposables = new();

    public CoopHudPresenter(ICoopHudView _view, ITeamMoney _teamMoney, ILocalPlayer _localPlayer, IGrindZone _grindZone, ICoopRun _run,
        IGoldenLogs _goldenLogs, NetworkManager _networkManager)
    {
        this._view = _view;
        this._teamMoney = _teamMoney;
        this._localPlayer = _localPlayer;
        this._grindZone = _grindZone;
        this._run = _run;
        this._goldenLogs = _goldenLogs;
        this._networkManager = _networkManager;
    }

    /// <summary>HUD를 보일지. 내 플레이어가 있고 씨앗 심기 연출·크레딧(Planting)이 아닐 때만 보인다(엔딩 뒤 계속하기에서는 다시 보인다).</summary>
    public static bool IsVisible(bool _hasPlayer, CoopRunState _state)
    {
        return _hasPlayer && _state != CoopRunState.Planting;
    }

    public void Start()
    {
        _view.SetVisible(false);
        _view.SetGrindPrompt(false);
        _view.SetBackpack(0, 0);

        // 한 프레임에 여러 번 바뀌어도(한 번 휘둘러 수십 그루) 글자는 다음 프레임에 한 번만 다시 쓴다.
        // ThrottleFirstLastFrame은 쓰지 않는다: R3 1.3.1은 값이 몰린 뒤 하나만 바뀌면 0을 다시 내보낸다.
        _teamMoney.Money.ThrottleLastFrame(1).Subscribe(_view.SetMoney).AddTo(_disposables);

        _goldenLogs.OnGoldenLog.Subscribe(_hit => _view.ShowGoldenLog(_hit.Gold)).AddTo(_disposables);

        // 내 플레이어가 바뀔 때마다 그 플레이어의 가방을 따라간다(없으면 0/0).
        _localPlayer.Player
            .Select(_player => _player == null
                ? Observable.Return((0, 0))
                : _player.Backpack.CountView.CombineLatest(_player.Backpack.CapacityView, (_count, _capacity) => (_count, _capacity)))
            .Switch()
            .ThrottleLastFrame(1)
            .Subscribe(_bag => _view.SetBackpack(_bag.Item1, _bag.Item2))
            .AddTo(_disposables);

        // 가방 밑 목재 회수 막대: 다음에 보낼 때까지 차오른다.
        CooldownSlotBinding.Bind((_isVisible, _, _left) => _view.SetRecallBar(_isVisible, 1f - _left), _localPlayer, _player => _player.Warp, _networkManager)
            .AddTo(_disposables);

        _localPlayer.Player
            .CombineLatest(_run.State, (_player, _state) => IsVisible(_player != null, _state))
            .DistinctUntilChanged()
            .Subscribe(_view.SetVisible)
            .AddTo(_disposables);

        // 가방이 가득 차 숲 나무를 못 베거나 길을 여는 도끼를 못 쓰면 화면 가운데에 이유를 잠깐 띄운다(유물 나무를 칠 때는 안 뜬다).
        _localPlayer.Player
            .Select(_player => _player == null || _player.Attack == null
                ? Observable.Empty<Unit>()
                : _player.Attack.OnBagFull
                    .Merge(_player.GiantAxe != null ? _player.GiantAxe.OnBagFull : Observable.Empty<Unit>()))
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
