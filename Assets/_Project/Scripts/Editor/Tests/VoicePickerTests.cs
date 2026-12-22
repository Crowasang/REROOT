using NUnit.Framework;

public class VoicePickerTests
{
    [Test]
    public void Take_NoHold_GoesAround()
    {
        VoicePicker _picker = new(3);

        Assert.AreEqual(0, _picker.Take(0f, 0f));
        Assert.AreEqual(1, _picker.Take(0f, 0f));
        Assert.AreEqual(2, _picker.Take(0f, 0f));
        Assert.AreEqual(0, _picker.Take(0f, 0f));
    }

    [Test]
    public void Take_HeldVoice_IsSkippedUntilItEnds()
    {
        VoicePicker _picker = new(2);
        Assert.AreEqual(0, _picker.Take(0f, 2f));

        Assert.AreEqual(1, _picker.Take(0.5f, 0f));
        Assert.AreEqual(1, _picker.Take(1f, 0f));
        Assert.AreEqual(0, _picker.Take(2f, 0f));
    }

    [Test]
    public void Take_AllHeld_TakesOneAndKeepsTheOthers()
    {
        VoicePicker _picker = new(2);
        _picker.Take(0f, 5f);
        _picker.Take(0f, 5f);

        Assert.AreEqual(0, _picker.Take(1f, 0f));
        Assert.AreEqual(0, _picker.Take(1f, 0f));
    }
}
