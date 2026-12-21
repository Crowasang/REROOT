using System;
using R3;
using VContainer.Unity;

// 게임을 켜고 처음 메인 화면이 뜰 때만 번쩍임 경고를 보인다. 넘기면 게임을 끌 때까지 다시 보이지 않는다.
public sealed class PhotosensitivityPresenter : IStartable, IDisposable
{
    private readonly IPhotosensitivityView _view;
    private readonly ILaunchNotice _notice;
    private readonly CompositeDisposable _disposables = new();

    public PhotosensitivityPresenter(IPhotosensitivityView _view, ILaunchNotice _notice)
    {
        this._view = _view;
        this._notice = _notice;
    }

    public void Start()
    {
        _view.SetVisible(!_notice.IsAcknowledged);
        _view.OnContinue.Subscribe(_ =>
        {
            _notice.Acknowledge();
            _view.SetVisible(false);
        }).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
