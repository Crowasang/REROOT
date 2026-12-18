using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// 개발용(에디터 전용): 플레이 모드가 아닐 때 호스트 세이브(save.json)를 고쳐 원하는 구간을 바로 열어 본다.
// 고치기 전 세이브는 persistentDataPath/dev-backup/에 시각을 붙여 남긴다. 고친 뒤 호스트로 이어하기(Continue)로 연다.
public static class DevSaveMenu
{
    private const string SAVE_FILE = "save.json";
    private const string BACKUP_FOLDER = "dev-backup";
    private const string COOP_SETTINGS_PATH = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";
    private const string RELIC_SETTINGS_PATH = "Assets/_Project/Data/Coop/RelicSettings_01_Default.asset";
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";

    [MenuItem("REROOT/Dev/Save/Forest 10%")]
    private static void Forest10() => CutForest(0.10f);

    [MenuItem("REROOT/Dev/Save/Forest 25%")]
    private static void Forest25() => CutForest(0.25f);

    [MenuItem("REROOT/Dev/Save/Forest 50%")]
    private static void Forest50() => CutForest(0.50f);

    [MenuItem("REROOT/Dev/Save/Forest 75%")]
    private static void Forest75() => CutForest(0.75f);

    [MenuItem("REROOT/Dev/Save/Forest 95%")]
    private static void Forest95() => CutForest(0.95f);

    [MenuItem("REROOT/Dev/Save/Reset Gold Upgrades")]
    private static void ResetGoldUpgrades()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        if (_catalog == null || !TryLoad(out SaveData _data))
        {
            return;
        }

        int _removed = 0;
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade != null && _upgrade.Currency == UpgradeCurrency.Wood && _data.CoopWorld.UpgradeLevels.Remove(_upgrade.Id))
            {
                _removed++;
            }
        }

        Write(_data, $"골드 강화 {_removed}개를 0으로(씨앗 강화·골드는 그대로)");
    }

    [MenuItem("REROOT/Dev/Save/Forest 10%", true)]
    [MenuItem("REROOT/Dev/Save/Forest 25%", true)]
    [MenuItem("REROOT/Dev/Save/Forest 50%", true)]
    [MenuItem("REROOT/Dev/Save/Forest 75%", true)]
    [MenuItem("REROOT/Dev/Save/Forest 95%", true)]
    [MenuItem("REROOT/Dev/Save/Reset Gold Upgrades", true)]
    private static bool IsNotPlaying()
    {
        // 플레이 중에는 자동 저장이 덮어쓰므로 막는다.
        return !EditorApplication.isPlaying;
    }

    // 가운데에서 가까운 나무부터 _fraction만큼 쓰러진 숲으로 바꾼다(나머지는 서 있고 맞은 체력은 지운다). 새로 쓰러진 유물 씨앗은 더한다.
    private static void CutForest(float _fraction)
    {
        CoopSettings _settings = AssetDatabase.LoadAssetAtPath<CoopSettings>(COOP_SETTINGS_PATH);
        RelicSettings _relics = AssetDatabase.LoadAssetAtPath<RelicSettings>(RELIC_SETTINGS_PATH);
        if (_settings == null || _relics == null || !TryLoad(out SaveData _data))
        {
            Debug.LogError("[개발 세이브] 설정 에셋을 찾지 못했거나 세이브가 없다.");
            return;
        }

        CoopWorldData _world = _data.CoopWorld;
        StageData _stage = _settings.TreeLayoutStage;
        using Forest _forest = new(_settings, _relics);
        if (_world.Forest == null || !_world.Forest.TryRestore(_forest, _stage, _settings.ForestLayoutVersion))
        {
            _forest.Spawn(_stage, new System.Random().Next(1, int.MaxValue));
        }

        int _count = Mathf.RoundToInt(_forest.TreeCount * _fraction);
        DevForestCut.Result _cut = DevForestCut.Cut(_forest, _count);
        _forest.Restore(_stage, _forest.Seed, _cut.FelledBits, new Dictionary<int, int>());

        _world.Forest = ForestSaveData.From(_forest, _settings.ForestLayoutVersion);
        _world.TreesFelled = _count;
        _world.Seeds += _cut.AddedSeeds;
        _world.IsCleared = false;
        Write(_data, $"숲 {_fraction:P0} 쓰러짐({_count:N0}그루), 새 유물 씨앗 +{_cut.AddedSeeds}");
    }

    private static string SavePath => Path.Combine(Application.persistentDataPath, SAVE_FILE);

    private static bool TryLoad(out SaveData _data)
    {
        _data = null;
        if (!File.Exists(SavePath))
        {
            Debug.LogWarning($"[개발 세이브] 세이브가 없다({SavePath}). 호스트로 한 번 열고 나온 뒤 쓴다.");
            return false;
        }

        _data = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(SavePath, Encoding.UTF8));
        if (_data?.CoopWorld == null)
        {
            Debug.LogWarning("[개발 세이브] 세이브에 협동 세계가 없다.");
            return false;
        }

        return true;
    }

    private static void Write(SaveData _data, string _what)
    {
        string _backupFolder = Path.Combine(Application.persistentDataPath, BACKUP_FOLDER);
        Directory.CreateDirectory(_backupFolder);
        string _backup = Path.Combine(_backupFolder, $"save-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.Copy(SavePath, _backup, true);
        File.WriteAllText(SavePath, JsonConvert.SerializeObject(_data, Formatting.Indented), Encoding.UTF8);
        Debug.Log($"[개발 세이브] {_what}. 이전 세이브: {_backup}");
    }
}
