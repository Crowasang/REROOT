using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 전체 화면·창 모드 설정을 화면에 넣는다(Root 계층). 고른 모드는 유니티가 기억하므로 세이브에 넣지 않는다.
// Alt+Enter로 바꾼 것도 설정에 되돌려 적어, 설정 창이 늘 지금 모드를 보인다. 에디터에서는 하지 않는다.
public sealed class DisplayModeApplier : IStartable, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly CompositeDisposable _disposables = new();

    public DisplayModeApplier(ISettingsService _settings)
    {
        this._settings = _settings;
    }

    public void Start()
    {
        if (Application.isEditor)
        {
            return;
        }

        _settings.IsFullscreen.Skip(1).Subscribe(Apply).AddTo(_disposables);
        Observable.EveryValueChanged(this, _ => Screen.fullScreen).Skip(1).Subscribe(_settings.SetFullscreen).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private static void Apply(bool _isFullscreen)
    {
        if (Screen.fullScreen == _isFullscreen)
        {
            return;
        }

        DisplayInfo _display = Screen.mainWindowDisplayInfo;
        Vector2Int _size = _isFullscreen ? new Vector2Int(_display.width, _display.height) : WindowSizePolicy.Size(_display.width, _display.height);
        Screen.SetResolution(_size.x, _size.y, _isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
