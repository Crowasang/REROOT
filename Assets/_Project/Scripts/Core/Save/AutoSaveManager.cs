using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 언제 저장할지만 정한다(Root 계층): 강화를 산 직후, 설정을 바꾼 뒤.
// 세션이 끝날 때 저장은 게임 씬의 SessionSaveTrigger가 맡는다. 앱 종료 시 저장은 SaveService가 직접 한다.
public sealed class AutoSaveManager : IStartable, IDisposable
{
    private readonly ISaveService _save;
    private readonly ISettingsService _settings;
    private readonly IKeyBindings _keys;
    private readonly ILocalizationService _localization;
    private readonly CompositeDisposable _subscriptions = new();

    public AutoSaveManager(ISaveService _save, ISettingsService _settings, IKeyBindings _keys, ILocalizationService _localization)
    {
        this._save = _save;
        this._settings = _settings;
        this._keys = _keys;
        this._localization = _localization;
    }

    public void Start()
    {
        // 설정(언어, 볼륨, 화면, 키)을 바꾸면 저장한다. 슬라이더는 움직이는 동안 계속 바뀌므로 멈추고 0.5초 뒤에 한 번만(일시정지 중에도 실제 시간으로).
        Observable.Merge(
                _localization.Language.Skip(1).AsUnitObservable(),
                _settings.MusicVolume.Skip(1).AsUnitObservable(),
                _settings.SfxVolume.Skip(1).AsUnitObservable(),
                _settings.FrameLimit.Skip(1).AsUnitObservable(),
                _settings.Quality.Skip(1).AsUnitObservable(),
                _settings.MasterVolume.Skip(1).AsUnitObservable(),
                _settings.MouseSensitivity.Skip(1).AsUnitObservable(),
                _settings.IsLookInverted.Skip(1).AsUnitObservable(),
                _settings.FieldOfView.Skip(1).AsUnitObservable(),
                _settings.HasScreenShake.Skip(1).AsUnitObservable(),
                _settings.IsChopToggle.Skip(1).AsUnitObservable(),
                _settings.IsMutedInBackground.Skip(1).AsUnitObservable(),
                _settings.Brightness.Skip(1).AsUnitObservable(),
                _keys.Version.Skip(1).AsUnitObservable())
            .Debounce(TimeSpan.FromSeconds(0.5), UnityTimeProvider.UpdateIgnoreTimeScale)
            .Subscribe(_ => _save.SaveAsync().Forget())
            .AddTo(_subscriptions);
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
    }
}
