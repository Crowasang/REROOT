using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEngine;

// 언어: 영어 원문을 키로 번역표에서 지금 언어 문장을 찾는다. 없으면 영어 그대로. 언어와 볼륨은 세이브에 남는다.
public class LocalizationTests
{
    private LocalizationTable _table;
    private LocalizationService _service;

    [SetUp]
    public void SetUp()
    {
        _table = ScriptableObject.CreateInstance<LocalizationTable>();
        SerializedObject _serialized = new(_table);
        SerializedProperty _entries = _serialized.FindProperty("_entries");
        _entries.arraySize = 2;
        _entries.GetArrayElementAtIndex(0).FindPropertyRelative("_english").stringValue = "Resume";
        _entries.GetArrayElementAtIndex(0).FindPropertyRelative("_korean").stringValue = "계속하기";
        _entries.GetArrayElementAtIndex(1).FindPropertyRelative("_english").stringValue = "Wood +{0}";
        _entries.GetArrayElementAtIndex(1).FindPropertyRelative("_korean").stringValue = "목재 +{0}";
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _service = new LocalizationService(_table);
        _service.SetLanguage(Language.English);
    }

    [TearDown]
    public void TearDown()
    {
        _service.Dispose();
        Object.DestroyImmediate(_table);
    }

    [Test]
    public void Text_FollowsLanguage_FallsBackToEnglish()
    {
        Assert.AreEqual("Resume", _service.Text("Resume"));

        _service.SetLanguage(Language.Korean);

        Assert.AreEqual("계속하기", _service.Text("Resume"));
        Assert.AreEqual("Quit", _service.Text("Quit"), "번역이 없으면 영어 원문");
        Assert.AreEqual("", _service.Text(null));
    }

    [Test]
    public void Text_TierName_TranslatesBaseAndKeepsRomanNumeral()
    {
        SerializedObject _serialized = new(_table);
        SerializedProperty _entries = _serialized.FindProperty("_entries");
        _entries.arraySize = 3;
        _entries.GetArrayElementAtIndex(2).FindPropertyRelative("_english").stringValue = "Sharp Axe";
        _entries.GetArrayElementAtIndex(2).FindPropertyRelative("_korean").stringValue = "날카로운 도끼";
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        var _service2 = new LocalizationService(_table);
        _service2.SetLanguage(Language.Korean);

        Assert.AreEqual("날카로운 도끼 IV", _service2.Text("Sharp Axe IV"));
        Assert.AreEqual("Iron Axe IV", _service2.Text("Iron Axe IV"), "앞부분 번역이 없으면 영어 그대로");
        _service2.Dispose();
    }

    [Test]
    public void Format_TranslatesThenFills()
    {
        _service.SetLanguage(Language.Korean);

        Assert.AreEqual("목재 +1,200", _service.Format("Wood +{0}", "1,200"));
    }

    [Test]
    public void SetLanguage_Notifies()
    {
        int _changes = 0;
        using var _subscription = _service.Language.Skip(1).Subscribe(_ => _changes++);

        _service.SetLanguage(Language.Korean);
        _service.SetLanguage(Language.Korean);

        Assert.AreEqual(1, _changes);
    }

    [Test]
    public void SaveAndLoad_KeepsLanguage()
    {
        _service.SetLanguage(Language.Korean);
        SaveData _data = new();
        _service.Write(_data);

        var _loaded = new LocalizationService(_table);
        _loaded.SetLanguage(Language.English);
        _loaded.Load(_data);

        Assert.AreEqual(Language.Korean, _loaded.Language.CurrentValue);
        _loaded.Dispose();
    }

    [Test]
    public void Settings_VolumesClampAndSave()
    {
        var _settings = new SettingsService();
        Assert.AreEqual(1f, _settings.MusicVolume.CurrentValue);

        _settings.SetMusicVolume(1.5f);
        _settings.SetSfxVolume(0.25f);
        Assert.AreEqual(1f, _settings.MusicVolume.CurrentValue);
        Assert.AreEqual(0.25f, _settings.SfxVolume.CurrentValue);

        SaveData _data = new();
        _settings.Write(_data);
        var _loaded = new SettingsService();
        _loaded.Load(_data);
        Assert.AreEqual(0.25f, _loaded.SfxVolume.CurrentValue);

        _settings.Dispose();
        _loaded.Dispose();
    }
}
