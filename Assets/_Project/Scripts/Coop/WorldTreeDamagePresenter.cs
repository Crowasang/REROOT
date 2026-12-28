using System;
using DG.Tweening;
using R3;
using VContainer.Unity;

// 세계수를 칠 때(모든 화면): 맞은 비율만큼 금이 밑동에서 위로 뻗는다(남은 정도가 눈으로 보인다). 절반이 넘으면 칠 때마다 잎이 떨어지고 삐걱거린다.
// 흔들림과 도끼 소리는 WorldTreeSync, 쓰러지는 장면은 WorldTreeFallScene이 맡는다.
public sealed class WorldTreeDamagePresenter : IStartable, IDisposable
{
    private readonly IWorldTreeHits _hits;
    private readonly WorldTreeSettings _settings;
    private readonly WorldTreeView _view;
    private readonly IWorldTreeEffects _effects;
    private readonly IAudioService _audio;
    private readonly CompositeDisposable _disposables = new();
    private Tween _tween;

    public WorldTreeDamagePresenter(IWorldTreeHits _hits, WorldTreeSettings _settings, WorldTreeView _view, IWorldTreeEffects _effects, IAudioService _audio)
    {
        this._hits = _hits;
        this._settings = _settings;
        this._view = _view;
        this._effects = _effects;
        this._audio = _audio;
    }

    public void Start()
    {
        _view.SetCrack(_hits.Ratio.CurrentValue);
        _hits.Ratio.Skip(1).Subscribe(GrowTo).AddTo(_disposables);
        _hits.OnHit.Where(_hit => !_hit.IsFelled && _hit.Ratio >= _settings.CreakFrom).Subscribe(_hit =>
        {
            _effects.DropLeaves(_hit.Point);
            _audio.PlaySfxAt(SoundId.WorldTreeCreak, _hit.Point);
        }).AddTo(_disposables);
    }

    public void Dispose()
    {
        _tween?.Kill();
        _disposables.Dispose();
    }

    private void GrowTo(float _ratio)
    {
        _tween?.Kill();
        // 되돌릴 때(줄어들 때)는 바로 지운다.
        if (_settings.CrackSeconds <= 0f || _ratio <= _view.Crack)
        {
            _view.SetCrack(_ratio);
            return;
        }

        _tween = DOVirtual.Float(_view.Crack, _ratio, _settings.CrackSeconds, _view.SetCrack).SetEase(Ease.OutCubic);
    }
}
