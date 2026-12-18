using System;
using R3;
using Unity.Netcode;
using VContainer;

// 팀 돈·씨앗(씬 NetworkBehaviour). 서버가 협동 팀 지갑(협동 씬의 IWallet)의 Wood·Seeds를 NetworkVariable에 써서 모든 컴퓨터가 같은 값을 본다.
public class TeamMoneySync : NetworkBehaviour, ITeamMoney
{
    private readonly NetworkVariable<long> _money = new();
    private readonly NetworkVariable<int> _seeds = new();
    private readonly ReactiveProperty<long> _moneyView = new(0);
    private readonly ReactiveProperty<int> _seedsView = new(0);
    private readonly CompositeDisposable _walletSubscriptions = new();

    private IWallet _wallet;

#if UNITY_EDITOR
    // 개발용(에디터 전용, 빌드에 없음): 메뉴 REROOT/Dev/Gold ×10이 플레이 중 호스트의 팀 골드를 늘린다.
    private const long DEV_MIN_GOLD = 10_000;
    private static event Action DevGoldTimesTen;

    public static void DevTimesTenGold()
    {
        DevGoldTimesTen?.Invoke();
    }

    private void HandleDevGoldTimesTen()
    {
        long _gold = _wallet.Wood.CurrentValue;
        _wallet.AddWood(Math.Max(DEV_MIN_GOLD, _gold * 9));
    }
#endif

    public ReadOnlyReactiveProperty<long> Money => _moneyView;
    public ReadOnlyReactiveProperty<int> Seeds => _seedsView;

    [Inject]
    public void Construct(IWallet _wallet)
    {
        this._wallet = _wallet;
    }

    public override void OnNetworkSpawn()
    {
        _money.OnValueChanged += HandleMoneyChanged;
        _seeds.OnValueChanged += HandleSeedsChanged;

        if (IsServer)
        {
            _walletSubscriptions.Clear();
            _wallet.Wood.Subscribe(_wood => _money.Value = _wood).AddTo(_walletSubscriptions);
            _wallet.Seeds.Subscribe(_value => _seeds.Value = _value).AddTo(_walletSubscriptions);
#if UNITY_EDITOR
            DevGoldTimesTen -= HandleDevGoldTimesTen;
            DevGoldTimesTen += HandleDevGoldTimesTen;
#endif
        }

        _moneyView.Value = _money.Value;
        _seedsView.Value = _seeds.Value;
    }

    public override void OnNetworkDespawn()
    {
        _money.OnValueChanged -= HandleMoneyChanged;
        _seeds.OnValueChanged -= HandleSeedsChanged;
        _walletSubscriptions.Clear();
#if UNITY_EDITOR
        DevGoldTimesTen -= HandleDevGoldTimesTen;
#endif
    }

    public override void OnDestroy()
    {
        _walletSubscriptions.Dispose();
        _moneyView.Dispose();
        _seedsView.Dispose();
        base.OnDestroy();
    }

    private void HandleMoneyChanged(long _previous, long _current)
    {
        _moneyView.Value = _current;
    }

    private void HandleSeedsChanged(int _previous, int _current)
    {
        _seedsView.Value = _current;
    }
}
