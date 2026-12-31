using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 가방·분쇄 강화 실제 값: 가방은 넉넉하고, 분쇄기는 가방 하나를 눈 깜짝할 새에 갈아 버리지 않는다.
// 예전에는 분쇄 II까지만 사도 가득 찬 가방이 3초 만에 갈리고, 씨앗 가방이 +150뿐이라 연쇄 파편을 따라가지 못했다.
public class BackpackGrinderBalanceTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";
    private const float MIN_GRIND_SECONDS = 6f;
    private const float MIN_BAG_STEP = 1.15f;
    private const float MIN_SOLO_THIRD_CARD_SPEED = 650f;

    private static readonly string[] BAGS = { "coop_roomy_pack_1", "coop_roomy_pack_2", "coop_roomy_pack_3", "coop_pack_mule" };
    private static readonly string[] SEED_BAGS = { "seed_deep_pockets_1", "seed_deep_pockets_2" };

    private UpgradeCatalog _catalog;
    private CoopSettings _settings;

    [SetUp]
    public void SetUp()
    {
        _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        _settings = AssetDatabase.LoadAssetAtPath<CoopSettings>(SETTINGS_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        Assert.IsNotNull(_settings, SETTINGS_PATH);
    }

    [Test]
    public void SeedBags_GrowWithTheWholeBackpack()
    {
        foreach (string _id in SEED_BAGS)
        {
            Assert.AreEqual(StatModifierType.Percent, Effect(_id, StatType.BackpackCapacity).ModifierType, _id);
        }
    }

    // 같은 순번의 가방·분쇄 카드를 다 샀을 때(혼자, 씨앗 강화 없이) 가득 찬 가방 하나를 가는 시간
    [Test]
    public void FullBackpack_IsNotGroundInAnInstant()
    {
        float _capacity = _settings.BackpackCapacity;
        float _grindMultiplier = 1f;
        for (int i = 0; i < BAGS.Length; i++)
        {
            string _grinderId = $"coop_grinder_overdrive_{i + 1}";
            _capacity += Total(BAGS[i], StatType.BackpackCapacity);
            _grindMultiplier += Total(_grinderId, StatType.GrindSpeed);
            float _seconds = _capacity / (_settings.GrindWoodPerSecond * _grindMultiplier);
            Assert.GreaterOrEqual(_seconds, MIN_GRIND_SECONDS, $"{BAGS[i]} + {_grinderId}");
        }
    }

    // 혼자일 때 분쇄 III까지 다 사도 들어오는 목재를 못 따라가 40분치가 쌓였다(2026-12-31 계산). 큰 도끼 두 자루까지의 벌이는 갈아야 한다
    [Test]
    public void SoloGrinder_KeepsUpAfterThirdCard()
    {
        float _multiplier = 1f;
        for (int i = 1; i <= 3; i++) _multiplier += Total($"coop_grinder_overdrive_{i}", StatType.GrindSpeed);
        Assert.GreaterOrEqual(_settings.GrindWoodPerSecond * _multiplier, MIN_SOLO_THIRD_CARD_SPEED);
    }

    [Test]
    public void EveryBagLevel_IsFelt()
    {
        float _capacity = _settings.BackpackCapacity;
        foreach (string _id in BAGS)
        {
            float _perLevel = Effect(_id, StatType.BackpackCapacity).ValuePerLevel;
            for (int i = 0; i < Find(_id).MaxLevel; i++)
            {
                Assert.GreaterOrEqual((_capacity + _perLevel) / _capacity, MIN_BAG_STEP, $"{_id} {i + 1}칸");
                _capacity += _perLevel;
            }
        }
    }

    private float Total(string _id, StatType _stat) => Effect(_id, _stat).ValuePerLevel * Find(_id).MaxLevel;

    private UpgradeEffect Effect(string _id, StatType _stat) => Find(_id).Effects.Single(_effect => _effect.Stat == _stat);

    private UpgradeData Find(string _id) => _catalog.Upgrades.Single(_upgrade => _upgrade.Id == _id);
}
