using System;
using R3;
using Unity.Netcode;
using UnityEngine;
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
    // 개발용(에디터 전용, 빌드에 없음): 플레이 중 호스트에서 이 컴포넌트를 오른쪽 클릭하거나 메뉴 REROOT/Dev/Gold x10으로 팀 골드·씨앗을 늘린다.
    // 자동 저장되므로 늘린 값이 호스트 세이브에도 남는다.
    private const long DEV_MIN_GOLD = 10_000;
    private const int DEV_SEEDS = 10;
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

    [ContextMenu("Dev/Gold +10,000")]
    private void DevAddGold()
    {
        if (DevCanUse())
        {
            _wallet.AddWood(DEV_MIN_GOLD);
        }
    }

    [ContextMenu("Dev/Gold x10")]
    private void DevTenfoldGold()
    {
        if (DevCanUse())
        {
            HandleDevGoldTimesTen();
        }
    }

    [ContextMenu("Dev/Seeds +10")]
    private void DevAddSeeds()
    {
        if (DevCanUse())
        {
            _wallet.AddSeeds(DEV_SEEDS);
        }
    }

    private bool DevCanUse()
    {
        if (IsSpawned && IsServer && _wallet != null)
        {
            return true;
        }

        Debug.LogWarning("[TeamMoneySync] 플레이 중 호스트에서만 쓸 수 있다.");
        return false;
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
