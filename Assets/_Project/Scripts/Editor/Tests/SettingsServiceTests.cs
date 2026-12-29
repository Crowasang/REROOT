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
}
