using NUnit.Framework;
using UnityEngine;

// 엔딩 연출 시간표: 경과 시간(초) → 단계와 그 단계 안 진행도
public class EndingTimelineTests
{
    private EndingSettings _settings;
    private EndingTimeline _timeline;

    [SetUp]
    public void SetUp()
    {
        _settings = ScriptableObject.CreateInstance<EndingSettings>();
        _timeline = new EndingTimeline(_settings);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_settings);
    }

    [Test]
    public void Total_IsSumOfPhases()
    {
        float _sum = _settings.GlowSeconds + _settings.ToppleSeconds + _settings.ImpactSeconds + _settings.FadeOutSeconds + _settings.BlackSeconds + _settings.FadeInSeconds + _settings.WalkSeconds
            + _settings.PlantSeconds + _settings.SproutSeconds + _settings.RingSeconds + _settings.HoldSeconds + _settings.CreditsSeconds;

        Assert.AreEqual(_sum, _timeline.TotalSeconds, 1e-4f);
    }

    [Test]
    public void Cinematic_AroundHalfMinuteBeforeCredits()
    {
        Assert.That(_timeline.StartOf(EndingPhase.Credits), Is.InRange(22f, 32f));
    }

    [Test]
    public void Start_GlowAtZero()
    {
        Assert.AreEqual(EndingPhase.Glow, _timeline.PhaseAt(0d));
        Assert.AreEqual(0f, _timeline.ProgressAt(0d), 1e-4f);
    }

    [Test]
    public void Negative_GlowAtZero()
    {
        Assert.AreEqual(EndingPhase.Glow, _timeline.PhaseAt(-3d));
        Assert.AreEqual(0f, _timeline.ProgressAt(-3d), 1e-4f);
    }

    [Test]
    public void PastTotal_Done()
    {
        Assert.AreEqual(EndingPhase.Done, _timeline.PhaseAt(_timeline.TotalSeconds));
        Assert.AreEqual(EndingPhase.Done, _timeline.PhaseAt(_timeline.TotalSeconds + 100d));
        Assert.AreEqual(1f, _timeline.ProgressAt(_timeline.TotalSeconds + 100d), 1e-4f);
    }

    [Test]
    public void Boundaries_MoveToNextPhase()
    {
        double _t = _timeline.StartOf(EndingPhase.Black);
        Assert.AreEqual(EndingPhase.Black, _timeline.PhaseAt(_t + 1e-3));
        _t += _settings.BlackSeconds;
        Assert.AreEqual(EndingPhase.FadeIn, _timeline.PhaseAt(_t + 1e-3));
        _t += _settings.FadeInSeconds;
        Assert.AreEqual(EndingPhase.Walk, _timeline.PhaseAt(_t + 1e-3));
        _t += _settings.WalkSeconds;
        Assert.AreEqual(EndingPhase.Plant, _timeline.PhaseAt(_t + 1e-3));
        _t += _settings.PlantSeconds;
        Assert.AreEqual(EndingPhase.Sprout, _timeline.PhaseAt(_t + 1e-3));
        _t += _settings.SproutSeconds;
        Assert.AreEqual(EndingPhase.Ring, _timeline.PhaseAt(_t + 1e-3));
        _t += _settings.RingSeconds;
        Assert.AreEqual(EndingPhase.Hold, _timeline.PhaseAt(_t + 1e-3));
    }

    [Test]
    public void Progress_HalfwayThroughWalk()
    {
        double _walkStart = _timeline.StartOf(EndingPhase.Walk);

        Assert.AreEqual(EndingPhase.Walk, _timeline.PhaseAt(_walkStart + _settings.WalkSeconds * 0.5));
        Assert.AreEqual(0.5f, _timeline.ProgressAt(_walkStart + _settings.WalkSeconds * 0.5), 1e-3f);
    }

    [Test]
    public void StartOf_GlowZero_DoneTotal()
    {
        Assert.AreEqual(0d, _timeline.StartOf(EndingPhase.Glow), 1e-6);
        Assert.AreEqual(_timeline.TotalSeconds, _timeline.StartOf(EndingPhase.Done), 1e-4);
    }

    [Test]
    public void Credits_AfterHold_LastsCreditsSeconds()
    {
        double _start = _timeline.StartOf(EndingPhase.Credits);
        Assert.AreEqual(_timeline.StartOf(EndingPhase.Hold) + _settings.HoldSeconds, _start, 1e-6);
        Assert.AreEqual(EndingPhase.Credits, _timeline.PhaseAt(_start + 0.01));
        Assert.AreEqual(_start + _settings.CreditsSeconds, _timeline.TotalSeconds, 1e-6);
        Assert.AreEqual(0.5f, _timeline.ProgressAt(_start + _settings.CreditsSeconds * 0.5), 1e-4f);
    }
}
