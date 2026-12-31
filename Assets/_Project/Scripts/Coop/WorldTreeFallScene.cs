using UnityEngine;

// 세계수가 쓰러지는 장면(모든 컴퓨터, EndingCinematicPresenter가 서버 시각에 맞춰 부른다):
// 음악이 멎고 금이 하얗게 밝아짐(Glow) → 멀리서 우지끈하며 줄기가 꺾여 기욺(Topple, 밑동은 남는다) → 땅에 부딪혀 큰 소리·먼지·약한 흔들림 한 번(Impact) → 까만 화면에서 치움.
// 카메라를 켜고 플레이어 조작을 막는 일은 EndingCinematicPresenter가 한다.
public sealed class WorldTreeFallScene
{
    // 부딪힐 때 카메라가 떨리는 빠르기(라디안/초)
    private const float SHAKE_SPEED = 58f;
    // 뒤로 빠지는 움직임을 기우는 동안과 부딪힌 뒤에 나누는 비율
    private const float PULL_BACK_BY_IMPACT = 0.85f;

    private readonly WorldTreeView _tree;
    private readonly WorldTreeSettings _settings;
    private readonly EndingSettings _ending;
    private readonly EndingCinematicView _view;
    private readonly IWorldTreeEffects _effects;
    private readonly IAudioService _audio;

    private Vector3? _side;
    private bool _isMusicStopped;
    private bool _isFovChanged;
    private readonly ISettingsService _playerSettings;
    private bool _hasToppled;
    private bool _hasLanded;

    public WorldTreeFallScene(WorldTreeView _tree, WorldTreeSettings _settings, EndingSettings _ending, EndingCinematicView _view,
        IWorldTreeEffects _effects, IAudioService _audio, ISettingsService _playerSettings)
    {
        this._tree = _tree;
        this._settings = _settings;
        this._ending = _ending;
        this._view = _view;
        this._effects = _effects;
        this._audio = _audio;
        this._playerSettings = _playerSettings;
    }

    public void Begin()
    {
        _side = null;
        _hasToppled = false;
        _hasLanded = false;
    }

    /// <summary>연출이 끝나거나 끊기면 멈춘 음악과 카메라 화각을 되돌린다. 세계수는 WorldTreePresenter가 다시 세운다.
    /// 방을 나가는 중이면(_isLeaving) 음악은 다음 화면이 틀게 둔다.</summary>
    public void Stop(bool _isLeaving = false)
    {
        RestoreFov();
        if (_isMusicStopped)
        {
            _isMusicStopped = false;
            if (!_isLeaving)
            {
                _audio.PlayMusic(MusicId.Forest);
            }
        }
    }

    /// <summary>매 프레임. _planter = 마지막에 친 사람 자리(나갔으면 null). 기울기 시작할 때 한 번만 읽는다.</summary>
    public void Tick(EndingPhase _phase, float _progress, Vector3? _planter)
    {
        if (EndingCinematicMath.IsWorldTreeGone(_phase))
        {
            _tree.SetModelVisible(false);
            Stop();
            return;
        }

        if (!_isMusicStopped)
        {
            _isMusicStopped = true;
            _audio.StopMusic();
        }

        _tree.SetCrackGlow(EndingCinematicMath.CrackGlow(_phase, _progress));
        if (!EndingCinematicMath.IsFallShot(_phase))
        {
            return;
        }

        _side ??= WorldTreeFallStage.Side(_tree.Position, _planter);
        Vector3 _direction = WorldTreeFallStage.FallDirection(_side.Value);
        float _fall = EndingCinematicMath.WorldTreeFall(_phase, _progress);
        _tree.SetFogScale(_settings.FallFogScale);
        // 금은 끝까지 뻗은 채 쓰러진다(늦게 들어왔거나 다시 보기면 그동안 친 기록이 없다).
        _tree.SetCrack(1f);
        _tree.SetFall(_direction, _fall * _settings.FallDegrees, _settings);
        PlayMoments(_phase, _direction);
        MoveCamera(_phase, _progress, _fall);
    }

    // 소리·먼지는 그 단계의 처음을 본 화면에서 한 번씩만.
    private void PlayMoments(EndingPhase _phase, Vector3 _direction)
    {
        if (_phase == EndingPhase.Topple && !_hasToppled)
        {
            _hasToppled = true;
            _audio.PlaySfx(SoundId.WorldTreeFall);
            _effects.RaiseBaseDust(_tree.Position);
        }

        if (_phase == EndingPhase.Impact && !_hasLanded)
        {
            _hasLanded = true;
            _audio.PlaySfx(SoundId.WorldTreeImpact);
            _effects.RaiseImpactDust(_tree.Position, _direction);
        }
    }

    private void MoveCamera(EndingPhase _phase, float _progress, float _fall)
    {
        float _pull = _phase switch
        {
            EndingPhase.Topple => _progress * PULL_BACK_BY_IMPACT,
            EndingPhase.Impact => Mathf.Lerp(PULL_BACK_BY_IMPACT, 1f, _progress),
            _ => 1f,
        };
        Vector3 _position = WorldTreeFallStage.CameraPosition(_tree.Position, _side.Value, _pull, _settings);
        Vector3 _look = WorldTreeFallStage.CameraLook(_tree.Position, _side.Value, _fall, _settings);
        float _shake = EndingCinematicMath.ImpactShake(_phase, _progress) * _settings.ImpactShakeDegrees;
        if (_shake > 0f && _playerSettings.HasScreenShake.CurrentValue)
        {
            float _angle = Mathf.Sin(_progress * _ending.ImpactSeconds * SHAKE_SPEED) * _shake * Mathf.Deg2Rad;
            _look += Vector3.up * (Mathf.Tan(_angle) * Vector3.Distance(_position, _look));
        }

        _view.SetCameraPose(_position, _look);
        _view.SetCameraFov(_settings.CameraFov);
        _isFovChanged = true;
    }

    private void RestoreFov()
    {
        if (_isFovChanged)
        {
            _isFovChanged = false;
            _view.ResetCameraFov();
        }
    }
}
