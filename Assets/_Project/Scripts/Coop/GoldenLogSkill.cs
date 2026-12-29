using Unity.Netcode;
using UnityEngine;

// 황금 통나무(씨앗 강화). 나무를 벤 휘두르기마다 한 번 굴려, 맞으면 그 휘두르기로 벤 목재 값의 몇 배를 바로 팀 골드로 준다.
// 가방 목재는 그대로 들어간다. 나무마다 굴리지 않으므로 한 번에 수백 그루를 베어도 하나만 나온다. 서버에서만 돈다.
public sealed class GoldenLogSkill : ISwingSkill
{
    private readonly IStatService _stats;
    private readonly IForest _forest;
    private readonly IWallet _wallet;
    private readonly CoopSettings _coopSettings;
    private readonly GoldenLogSettings _settings;
    private readonly SkillEffects _effects;
    private readonly NetworkManager _networkManager;

    public GoldenLogSkill(IStatService _stats, IForest _forest, IWallet _wallet, CoopSettings _coopSettings, GoldenLogSettings _settings,
        SkillEffects _effects, NetworkManager _networkManager)
    {
        this._stats = _stats;
        this._forest = _forest;
        this._wallet = _wallet;
        this._coopSettings = _coopSettings;
        this._settings = _settings;
        this._effects = _effects;
        this._networkManager = _networkManager;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (_context.FelledPositions.Count == 0 || !ChanceRoll.Hit(_stats.Evaluate(StatType.GoldenLogChance, 0f), Random.value))
        {
            return;
        }

        // 나무 보상은 숲 어디서나 같아(IForest.RewardFor) 아무 자리로 구한다. 인원 보정은 가방 목재와 같게 곱한다(WoodChunkSpawner).
        int _players = Mathf.Max(1, _networkManager.ConnectedClientsIds.Count);
        float _scale = PlayerCountScaling.Multiplier(_players, _coopSettings.RewardPerExtraPlayer);
        int _wood = Mathf.RoundToInt(_stats.Evaluate(StatType.WoodGain, _forest.RewardFor(_forest.PlacementOf(0))) * _scale);
        long _gold = GoldenLog.Gold(_context.FelledPositions.Count, _wood, GoldPerWood.Evaluate(_stats, _coopSettings, _players),
            _settings.GoldMultiplier);
        _wallet.AddWood(_gold);
        _effects.PlayGoldenLog(_context.OwnerClientId, GoldenLog.Nearest(_context.FelledPositions, _context.AttackPoint), _gold);
    }
}
