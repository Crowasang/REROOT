using System;
using R3;
using VContainer.Unity;

// 협동 씬에서 무엇을 언제 틀지 정한다. 실제 소리는 IAudioService가 낸다.
// 나무 찍기·쓰러짐과 분쇄기 투입은 그 위치에서(3D), 내 휘두르기·강화 구매는 화면 전체로 들린다. 팀 돈 증가는 분쇄 중 계속 울려 시끄러워서 소리를 내지 않는다.
public sealed class CoopSoundPresenter : IStartable, IDisposable
{
    private readonly IAudioService _audio;
    private readonly IForest _forest;
    private readonly ITeamUpgrades _teamUpgrades;
    private readonly ICoopCursor _cursor;
    private readonly ILocalPlayer _localPlayer;
    private readonly IGrindZone _grinder;
    private readonly ICreditsRoll _credits;
    private readonly IGiantAxeImpacts _giantAxe;
    private readonly ICleansingWaveCasts _cleansingWave;
    private readonly IGoldenLogs _goldenLogs;
    private readonly IRollingLogs _rollingLogs;
    private readonly CompositeDisposable _disposables = new();

    public CoopSoundPresenter(IAudioService _audio, IForest _forest, ITeamUpgrades _teamUpgrades,
        ICoopCursor _cursor, ILocalPlayer _localPlayer, IGrindZone _grinder, ICreditsRoll _credits, IGiantAxeImpacts _giantAxe,
        ICleansingWaveCasts _cleansingWave, IGoldenLogs _goldenLogs, IRollingLogs _rollingLogs)
    {
        this._audio = _audio;
        this._forest = _forest;
        this._teamUpgrades = _teamUpgrades;
        this._cursor = _cursor;
        this._localPlayer = _localPlayer;
        this._grinder = _grinder;
        this._credits = _credits;
        this._giantAxe = _giantAxe;
        this._cleansingWave = _cleansingWave;
        this._goldenLogs = _goldenLogs;
        this._rollingLogs = _rollingLogs;
    }

    public void Start()
    {
        // 내 플레이어가 생긴 뒤(접속된 뒤)에 튼다. 에디터에서 협동 씬을 바로 실행하면 접속 없이 열렸다가 메인 화면으로 넘어가는데, 그때 숲 배경음이 먼저 나오지 않게 한다.
        // 엔딩 크레딧 도중에 들어왔으면 크레딧 곡을 그대로 둔다.
        _localPlayer.Player.Where(_player => _player != null).Take(1)
            .Subscribe(_ => _audio.PlayMusic(_credits.IsRolling.CurrentValue ? MusicId.Credits : MusicId.Forest)).AddTo(_disposables);
        // 엔딩 크레딧이 올라가는 동안은 크레딧 곡, 끝나면 숲 배경음으로 돌아간다.
        _credits.IsRolling.Skip(1)
            .Subscribe(_isRolling => _audio.PlayMusic(_isRolling ? MusicId.Credits : MusicId.Forest)).AddTo(_disposables);
        _cursor.IsMenuOpen.Subscribe(_isOpen => _audio.SetMusicDucked(_isOpen)).AddTo(_disposables);

        // 나무 맞음은 모든 화면에서 온다(호스트는 직접, 참가자는 NetworkForest RPC로).
        _forest.OnTreeHit.Subscribe(_hit =>
        {
            _audio.PlaySfxAt(SoundId.Chop, _hit.Position);
            if (_hit.IsFelled)
            {
                _audio.PlaySfxAt(SoundId.TreeFall, _hit.Position);
            }
        }).AddTo(_disposables);

        _localPlayer.Player
            .Select(_player => _player == null || _player.Attack == null ? Observable.Empty<Unit>() : _player.Attack.OnSwing)
            .Switch()
            .Subscribe(_ => _audio.PlaySfx(SoundId.Swing))
            .AddTo(_disposables);

        // 점프·착지 소리는 내 화면에서만 난다(놀이용이라 남의 점프 소리는 시끄럽기만 하다).
        Observable<FirstPersonMovement> _myMovement = _localPlayer.Player
            .Select(_player => _player == null ? null : _player.Movement);
        _myMovement.Select(_movement => _movement == null ? Observable.Empty<Unit>() : _movement.OnJumped).Switch()
            .Subscribe(_ => _audio.PlaySfx(SoundId.Jump)).AddTo(_disposables);
        _myMovement.Select(_movement => _movement == null ? Observable.Empty<Unit>() : _movement.OnLanded).Switch()
            .Subscribe(_ => _audio.PlaySfx(SoundId.Land)).AddTo(_disposables);

        // 사람·일꾼이 넣든 순간이동이 넣든 넣은 총량이 늘면 투입구에서 소리가 난다.
        // 안에 든 양(StoredView)은 갈기가 빠르면 안 늘어서 쓰지 않는다.
        _grinder.FedTotalView.Pairwise().Where(_pair => _pair.Current > _pair.Previous)
            .Subscribe(_ => _audio.PlaySfxAt(SoundId.Feed, _grinder.DropPoint)).AddTo(_disposables);

        // 길을 여는 도끼가 박히는 소리는 쓴 사람 자리에서 난다(모든 화면).
        _giantAxe.OnImpact.Subscribe(_lane => _audio.PlaySfxAt(SoundId.GiantAxe, _lane.Origin)).AddTo(_disposables);
        _cleansingWave.OnCast.Subscribe(_center => _audio.PlaySfxAt(SoundId.CleansingWave, _center)).AddTo(_disposables);

        _rollingLogs.OnRoll.Subscribe(_lane => _audio.PlaySfxAt(SoundId.RollingLog, _lane.Origin)).AddTo(_disposables);
        _goldenLogs.OnGoldenLog.Subscribe(_ => _audio.PlaySfx(SoundId.Reward)).AddTo(_disposables);

        _teamUpgrades.OnPurchaseResult.Where(_result => _result.IsSuccess)
            .Subscribe(_ => _audio.PlaySfx(SoundId.UpgradeBuy)).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
