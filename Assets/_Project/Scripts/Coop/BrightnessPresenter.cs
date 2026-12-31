using System;
using R3;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;
using Object = UnityEngine.Object;

// 설정의 밝기를 3D 화면에 넣는다(UI 글자는 그대로). 씬의 화면 보정(VolumeProfile_01_Coop)이 안 쓰는 감마만 덮으므로 원래 색 보정은 남는다.
// 감마를 쓰는 이유: 노출은 밝은 하늘까지 날려 버리지만 감마는 어두운 숲 바닥부터 밝힌다.
public sealed class BrightnessPresenter : IStartable, IDisposable
{
    // 밝기 0.5~1.5를 감마 보정 -0.35~0.35로
    private const float GAMMA_PER_BRIGHTNESS = 0.7f;
    private const float PRIORITY = 100f;

    private readonly ISettingsService _settings;
    private VolumeProfile _profile;
    private Volume _volume;
    private IDisposable _subscription;

    public BrightnessPresenter(ISettingsService _settings)
    {
        this._settings = _settings;
    }

    public void Start()
    {
        _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        LiftGammaGain _color = _profile.Add<LiftGammaGain>();
        _volume = new GameObject("Brightness").AddComponent<Volume>();
        _volume.isGlobal = true;
        _volume.priority = PRIORITY;
        _volume.sharedProfile = _profile;
        _subscription = _settings.Brightness.Subscribe(_brightness =>
            _color.gamma.Override(new Vector4(1f, 1f, 1f, (_brightness - ViewSettingsPolicy.DEFAULT_BRIGHTNESS) * GAMMA_PER_BRIGHTNESS)));
    }

    public void Dispose()
    {
        _subscription?.Dispose();
        if (_volume != null)
        {
            Object.Destroy(_volume.gameObject);
        }

        if (_profile != null)
        {
            Object.Destroy(_profile);
        }
    }
}
