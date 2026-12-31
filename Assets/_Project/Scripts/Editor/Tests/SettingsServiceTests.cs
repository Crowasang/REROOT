using NUnit.Framework;

// 설정 저장: 그래픽 품질은 직접 고른 것만 저장한다. 안 고른 PC는 켤 때마다 그래픽 카드를 보고 정한다.
public class SettingsServiceTests
{
    [Test]
    public void AutomaticQuality_IsNotSavedAsPicked()
    {
        SettingsService _settings = new();
        SaveData _data = new();
        _settings.Load(_data);
        _settings.Write(_data);

        Assert.AreEqual(-1, _data.PickedQuality);
    }

    [Test]
    public void PickedQuality_SurvivesSaveAndLoad()
    {
        SettingsService _settings = new();
        _settings.SetQuality(GraphicsQuality.Medium);
        SaveData _data = new();
        _settings.Write(_data);

        SettingsService _next = new();
        _next.Load(_data);
        SaveData _again = new();
        _next.Write(_again);

        Assert.AreEqual(GraphicsQuality.Medium, _next.Quality.CurrentValue);
        Assert.AreEqual((int)GraphicsQuality.Medium, _again.PickedQuality);
    }

    [Test]
    public void ViewSettings_SurviveSaveAndLoad()
    {
        SettingsService _settings = new();
        _settings.SetMasterVolume(0.4f);
        _settings.SetMouseSensitivity(1.6f);
        _settings.SetFieldOfView(82f);
        _settings.SetLookInverted(true);
        _settings.SetScreenShake(false);
        _settings.SetChopToggle(true);
        _settings.SetMutedInBackground(true);
        _settings.SetBrightness(1.2f);
        SaveData _data = new();
        _settings.Write(_data);

        SettingsService _next = new();
        _next.Load(_data);

        Assert.AreEqual(0.4f, _next.MasterVolume.CurrentValue, 0.001f);
        Assert.AreEqual(1.6f, _next.MouseSensitivity.CurrentValue, 0.001f);
        Assert.AreEqual(82f, _next.FieldOfView.CurrentValue, 0.001f);
        Assert.IsTrue(_next.IsLookInverted.CurrentValue);
        Assert.IsFalse(_next.HasScreenShake.CurrentValue);
        Assert.IsTrue(_next.IsChopToggle.CurrentValue);
        Assert.IsTrue(_next.IsMutedInBackground.CurrentValue);
        Assert.AreEqual(1.2f, _next.Brightness.CurrentValue, 0.001f);
    }

    // 이 설정이 없던 세이브로 켜도 지금까지와 똑같이 보이고 움직인다.
    [Test]
    public void OldSave_KeepsTheLookItHad()
    {
        SettingsService _settings = new();
        _settings.Load(new SaveData());

        Assert.AreEqual(1f, _settings.MasterVolume.CurrentValue);
        Assert.AreEqual(1f, _settings.MouseSensitivity.CurrentValue);
        Assert.AreEqual(70f, _settings.FieldOfView.CurrentValue);
        Assert.IsFalse(_settings.IsLookInverted.CurrentValue);
        Assert.IsTrue(_settings.HasScreenShake.CurrentValue);
        Assert.IsFalse(_settings.IsChopToggle.CurrentValue);
        Assert.IsFalse(_settings.IsMutedInBackground.CurrentValue);
        Assert.AreEqual(1f, _settings.Brightness.CurrentValue);
    }

    [TestCase(0f, 0.5f)]
    [TestCase(9f, 1.5f)]
    [TestCase(1.03f, 1.05f)]
    public void Brightness_StaysInRange(float _value, float _expected)
    {
        SettingsService _settings = new();
        _settings.SetBrightness(_value);

        Assert.AreEqual(_expected, _settings.Brightness.CurrentValue, 0.001f);
    }

    // 감도 0이면 시점이 아예 안 돌아 설정을 되돌리기 어렵고, 시야각이 너무 크면 팔이 잘려 보인다.
    [TestCase(0f, 5f, 0.1f, 55f)]
    [TestCase(99f, 179f, 3f, 90f)]
    public void ViewSettings_StayInRange(float _sensitivity, float _fov, float _expectedSensitivity, float _expectedFov)
    {
        SettingsService _settings = new();
        _settings.SetMouseSensitivity(_sensitivity);
        _settings.SetFieldOfView(_fov);

        Assert.AreEqual(_expectedSensitivity, _settings.MouseSensitivity.CurrentValue, 0.001f);
        Assert.AreEqual(_expectedFov, _settings.FieldOfView.CurrentValue, 0.001f);
    }
}
