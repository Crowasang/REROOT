using System;
using R3;
using VContainer.Unity;

// 서버 전용 진입점. 유물 나무가 쓰러지면 팀 지갑에 그 유물의 씨앗을 넣는다(모든 화면은 팀 씨앗 동기화로 본다).
// NetworkForest.OnTreeFelledOnServer는 서버에서만 오므로 클라이언트에서는 아무 일도 없다.
public sealed class RelicSeedRewarder : IStartable, IDisposable
{
    private readonly NetworkForest _networkForest;
    private readonly IForest _forest;
    private readonly IWallet _wallet;
    private IDisposable _subscription;

    public RelicSeedRewarder(NetworkForest _networkForest, IForest _forest, IWallet _wallet)
    {
        this._networkForest = _networkForest;
        this._forest = _forest;
        this._wallet = _wallet;
    }

    public void Start()
    {
        _subscription = _networkForest.OnTreeFelledOnServer
            .Where(_forest.IsRelic)
            .Subscribe(_index => _wallet.AddSeeds(_forest.RelicSeedsOf(_index)));
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
