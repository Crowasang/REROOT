using System;
using R3;
using Unity.Netcode;
using VContainer;

// 팀 돈(씬 NetworkBehaviour). 서버가 협동 팀 지갑(협동 씬의 IWallet).Wood를 NetworkVariable에 써서 모든 컴퓨터가 같은 값을 본다.
public class TeamMoneySync : NetworkBehaviour, ITeamMoney
{
    private readonly NetworkVariable<int> _money = new();
    private readonly ReactiveProperty<int> _moneyView = new(0);

    private IWallet _wallet;
    private IDisposable _walletSubscription;

    public ReadOnlyReactiveProperty<int> Money => _moneyView;

    [Inject]
    public void Construct(IWallet _wallet)
    {
        this._wallet = _wallet;
    }

    public override void OnNetworkSpawn()
    {
        _money.OnValueChanged += HandleMoneyChanged;

        if (IsServer)
        {
            // TODO: 협동 세이브(호스트 세이브)에 팀 지갑 저장 (다음 계획) (Claude)
            _walletSubscription?.Dispose();
            _walletSubscription = _wallet.Wood.Subscribe(_wood => _money.Value = _wood);
        }

        _moneyView.Value = _money.Value;
    }

    public override void OnNetworkDespawn()
    {
        _money.OnValueChanged -= HandleMoneyChanged;
        _walletSubscription?.Dispose();
        _walletSubscription = null;
    }

    public override void OnDestroy()
    {
        _walletSubscription?.Dispose();
        _moneyView.Dispose();
        base.OnDestroy();
    }

    private void HandleMoneyChanged(int _previous, int _current)
    {
        _moneyView.Value = _current;
    }
}
