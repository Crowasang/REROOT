using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 엔딩 씨앗 심기 연출(모든 컴퓨터). 판이 Planting이 되면 서버 시각(PlantStartTime부터 지난 초)으로 같은 장면을 재생한다:
// 세계수의 금이 하얗게 빛나고 쓰러짐(WorldTreeFallScene, 멀리서 찍는다) → 암전(까만 화면에서 세계수를 치운다) → 자리 잡기(심는 사람은 조금 떨어진 곳, 나머지는 심는 자리 앞 반원) → 걷기 → 쪼그려 심기 → 싹 → 초록 물결 → 머묾.
// 끝나면 호스트가 판을 끝내고(Ended) 엔딩 창이 열린다. 늦게 들어온 사람은 지금 단계부터 본다.
// 각자 자기 플레이어만 옮긴다(소유자 권한 NetworkTransform). 심는 동작은 모든 화면이 그 사람 몸에 각자 튼다.
public sealed class EndingCinematicPresenter : IStartable, IDisposable
{
    // 씨앗을 땅에 놓을 때 살짝 띄운다(바닥에 묻히지 않게).
    private const float SEED_GROUND_HEIGHT = 0.05f;

    private readonly ICoopRun _run;
    private readonly CoopRunSync _runSync;
    private readonly NetworkManager _networkManager;
    private readonly ILocalPlayer _localPlayer;
    private readonly IForest _forest;
    private readonly ForestPurifier _purifier;
    private readonly EndingSettings _settings;
    private readonly WorldTreeSettings _worldTreeSettings;
    private readonly WorldTreeView _worldTree;
    private readonly EndingCinematicView _view;
    private readonly IScreenFadeView _fade;
    private readonly WorldTreeFallScene _fallScene;
    private readonly EndingTimeline _timeline;
    private readonly CompositeDisposable _disposables = new();
    private readonly List<ulong> _playerIds = new();
    private readonly List<Vector3> _otherSpots = new();

    private IDisposable _frame;
    private bool _isPlaying;
    private bool _isPlaced;
    private bool _hasPlayedPlant;
    private bool _hasRequestedEnd;
    private bool _hasArrived;
    private EndingPhase _arrivalPhase;
    private CoopPlayer _placedPlayer;
    private CoopPlayer _planter;
    // 도끼를 내려놓은 심는 사람(나가서 _planter가 비어도 끝날 때 되돌리려고 따로 든다)
    private CoopPlayer _axeDownPlayer;
    // 걷기 빠르기를 맞춰 둔 심는 사람(끝날 때 되돌린다)
    private CoopPlayer _walkPlayer;

    public EndingCinematicPresenter(ICoopRun _run, CoopRunSync _runSync, NetworkManager _networkManager, ILocalPlayer _localPlayer,
        IForest _forest, ForestPurifier _purifier, EndingSettings _settings, WorldTreeSettings _worldTreeSettings,
        WorldTreeView _worldTree, EndingCinematicView _view, IScreenFadeView _fade, WorldTreeFallScene _fallScene)
    {
        this._run = _run;
        this._runSync = _runSync;
        this._networkManager = _networkManager;
        this._localPlayer = _localPlayer;
        this._forest = _forest;
        this._purifier = _purifier;
        this._settings = _settings;
        this._worldTreeSettings = _worldTreeSettings;
        this._worldTree = _worldTree;
        this._view = _view;
        this._fade = _fade;
        this._fallScene = _fallScene;
        _timeline = new EndingTimeline(_settings);
    }

    private Vector3 Grinder => _view.GrinderPosition;
    private Vector3 Front => _view.GrinderFront;
    private Vector3 PlantPoint => EndingStage.PlantPoint(Grinder, Front, _settings);

    public void Start()
    {
        _fade.SetAlpha(0f);
        _run.State.Subscribe(HandleState).AddTo(_disposables);
    }

    public void Dispose()
    {
        Stop(true);
        _disposables.Dispose();
    }

    private void HandleState(CoopRunState _state)
    {
        switch (_state)
        {
            case CoopRunState.Planting:
                Begin();
                break;
            case CoopRunState.Ended:
                // 연출을 보던 중이면 마무리하고, 엔딩을 본 세이브를 다시 열었으면 싹만 다 자란 채 둔다.
                Stop();
                _view.ShowSprout(PlantPoint, 1f);
                break;
            default:
                // 개발 메뉴 Back To Playing 등으로 심기가 풀리면 원래대로.
                // 방을 나갈 때도 상태가 Playing으로 돌아오며 여기로 온다. 그때는 숲 음악을 다시 틀지 않는다.
                Stop(_networkManager == null || !_networkManager.IsListening || _networkManager.ShutdownInProgress);
                _view.HideSprout();
                _purifier.SetRing(0f, 0f);
                break;
        }
    }

    private void Begin()
    {
        if (_isPlaying)
        {
            return;
        }

        _isPlaying = true;
        _isPlaced = false;
        _hasPlayedPlant = false;
        _hasRequestedEnd = false;
        _hasArrived = false;
        _planter = null;
        _fallScene.Begin();
        _purifier.SetRing(0f, 0f);
        // 엔딩에서 다시 보기(개발 메뉴)로 들어오면 다 자란 싹이 남아 있다.
        _view.HideSprout();
        _frame = Observable.EveryUpdate().Subscribe(_ => Tick());
    }

    private void Stop(bool _isLeaving = false)
    {
        _frame?.Dispose();
        _frame = null;
        if (!_isPlaying)
        {
            return;
        }

        _isPlaying = false;
        _fallScene.Stop(_isLeaving);
        _fade.SetAlpha(0f);
        _view.SetCameraActive(false);
        _view.HideSeed();
        _view.HideGroundAxe();
        if (_axeDownPlayer != null)
        {
            _axeDownPlayer.BodyAnimation.SetAxeHeld(true);
            _axeDownPlayer = null;
        }

        if (_walkPlayer != null)
        {
            _walkPlayer.BodyAnimation.SetWalkPace(0f);
            _walkPlayer = null;
        }

        if (_placedPlayer != null)
        {
            _placedPlayer.ExitCinematic();
            _placedPlayer = null;
        }
    }

    private void Tick()
    {
        if (_networkManager == null || !_networkManager.IsListening)
        {
            return;
        }

        double _elapsed = _networkManager.ServerTime.Time - _run.PlantStartTime.CurrentValue;
        EndingPhase _phase = _timeline.PhaseAt(_elapsed);
        float _progress = _timeline.ProgressAt(_elapsed);

        // 처음 연출을 맞은 단계를 기억한다: 늦게 들어온 사람은 까만 동안이 지났으면 암전 없이 바로 본다.
        if (!_hasArrived)
        {
            _hasArrived = true;
            _arrivalPhase = _phase;
        }

        _fade.SetAlpha(EndingCinematicMath.ScreenAlpha(_arrivalPhase, _phase, _progress));
        if (EndingCinematicMath.IsFallShot(_phase))
        {
            // 조작을 막고 멀리서 찍는다. 플레이어는 세계수 밑에 선 그대로 화면에 보인다.
            EnterView();
            if (_planter == null)
            {
                _planter = FindPlayers(_run.PlanterClientId.CurrentValue);
            }
        }

        // 막 들어와 내 플레이어가 아직 없으면 기다린다: 플레이어가 생길 때 숲 음악이 켜지므로 그 뒤에 멈춰야 한다.
        if (_localPlayer.Player.CurrentValue == null)
        {
            return;
        }

        _fallScene.Tick(_phase, _progress, _planter != null ? _planter.transform.position : null);
        if (_phase < EndingPhase.Black)
        {
            return;
        }

        if (!_isPlaced)
        {
            Place(_phase);
        }

        if (_planter != null && !_planter.IsSpawned)
        {
            // 심는 사람이 나갔다: 연출은 이어지고 씨앗은 심는 자리에 나타난다.
            _planter = null;
        }

        UpdatePlanter(_phase, _progress);
        UpdateSeedAndSprout(_phase, _progress);
        UpdateCamera(_phase, _progress);
        UpdateRing(_phase, _progress);

        if (_phase == EndingPhase.Done && !_hasRequestedEnd)
        {
            _hasRequestedEnd = true;
            if (_runSync.IsServer)
            {
                _runSync.ServerEnd();
            }
        }
    }

    // 내 플레이어의 조작을 막고 연출 카메라로 바꾼다(이미 바꿨으면 그대로). 내 플레이어가 아직 없으면 false.
    private bool EnterView()
    {
        if (_placedPlayer != null)
        {
            return true;
        }

        CoopPlayer _me = _localPlayer.Player.CurrentValue;
        if (_me == null)
        {
            return false;
        }

        _view.SetCameraActive(true);
        _me.EnterCinematic(_view.Camera);
        _placedPlayer = _me;
        return true;
    }

    // 까만 동안(또는 늦게 들어온 순간) 한 번: 내 플레이어를 자리에 놓는다.
    private void Place(EndingPhase _phase)
    {
        if (!EnterView())
        {
            return;
        }

        CoopPlayer _me = _placedPlayer;
        _isPlaced = true;
        _planter = FindPlayers(_run.PlanterClientId.CurrentValue);

        Vector3 _plant = PlantPoint;
        if (_me.OwnerClientId == _run.PlanterClientId.CurrentValue)
        {
            // 걷기가 이미 지났으면 심는 자리 앞에 바로 선다.
            Vector3 _spot = _phase <= EndingPhase.Walk
                ? EndingStage.PlanterStart(_plant, Front, _settings)
                : EndingStage.PlanterStand(_plant, Front, _settings);
            _me.CinematicPlace(_spot, EndingStage.PlanterLook(_spot, Front));
        }
        else
        {
            int _index = EndingCinematicMath.WatcherIndex(_me.OwnerClientId, _run.PlanterClientId.CurrentValue, _playerIds);
            if (_arrivalPhase > EndingPhase.Black)
            {
                // 도중에 들어왔다: 먼저 선 사람들은 자리를 바꾸지 않으므로 빈자리를 찾는다.
                _index = EndingStage.FreeWatcherIndex(_plant, Front, _index, _otherSpots, _settings);
            }

            _me.CinematicPlace(EndingStage.WatcherSpot(_plant, Front, _index, _settings), _plant);
        }
    }

    // 심는 사람은 도끼를 들고 걸어와 무릎 꿇으며 오른쪽 옆 땅에 내려놓는다(모든 화면). 빈 오른손으로 씨앗을 심는다.
    private void PutDownAxe()
    {
        if (_planter == null || _axeDownPlayer != null)
        {
            return;
        }

        _planter.BodyAnimation.SetAxeHeld(false);
        _axeDownPlayer = _planter;
        _view.ShowGroundAxe(EndingStage.GroundAxeSpot(PlantPoint, Front, _settings), Front);
    }

    // 지금 있는 플레이어 번호와 남들이 선 자리를 모으고, 심는 사람을 돌려준다(없으면 null).
    private CoopPlayer FindPlayers(ulong _planterId)
    {
        _playerIds.Clear();
        _otherSpots.Clear();
        CoopPlayer _found = null;
        foreach (NetworkObject _object in _networkManager.SpawnManager.SpawnedObjectsList)
        {
            if (!_object.TryGetComponent(out CoopPlayer _player))
            {
                continue;
            }

            _playerIds.Add(_player.OwnerClientId);
            if (!_player.IsOwner)
            {
                _otherSpots.Add(_player.transform.position);
            }

            if (_player.OwnerClientId == _planterId)
            {
                _found = _player;
            }
        }

        return _found;
    }

    private void UpdatePlanter(EndingPhase _phase, float _progress)
    {
        if (_planter == null)
        {
            return;
        }

        if (_walkPlayer == null)
        {
            _walkPlayer = _planter;
            _planter.BodyAnimation.SetWalkPace(_settings.WalkDistance / _settings.WalkSeconds);
        }

        Vector3 _plant = PlantPoint;
        if (_phase == EndingPhase.Walk && _planter.IsOwner)
        {
            Vector3 _from = EndingStage.PlanterStart(_plant, Front, _settings);
            Vector3 _to = EndingStage.PlanterStand(_plant, Front, _settings);
            Vector3 _at = Vector3.Lerp(_from, _to, _progress);
            _planter.CinematicMove(_at, EndingStage.PlanterLook(_at, Front));
        }

        // 심기 시작에 들어온 화면만 동작을 튼다(그 뒤에 들어온 사람은 이미 서 있는 모습).
        if (_phase == EndingPhase.Plant && !_hasPlayedPlant)
        {
            _hasPlayedPlant = true;
            if (_planter.IsOwner)
            {
                Vector3 _stand = EndingStage.PlanterStand(_plant, Front, _settings);
                _planter.CinematicPlace(_stand, EndingStage.PlanterLook(_stand, Front));
            }

            if (_progress < _settings.PlantMoment)
            {
                _planter.BodyAnimation.PlayPlantOnBody();
            }
        }

        if (EndingCinematicMath.HasReached(_phase, _progress, EndingPhase.Plant, _settings.AxeDownMoment))
        {
            PutDownAxe();
        }
    }

    private void UpdateSeedAndSprout(EndingPhase _phase, float _progress)
    {
        Vector3 _plant = PlantPoint;
        bool _isPlanted = EndingCinematicMath.HasReached(_phase, _progress, EndingPhase.Plant, _settings.PlantMoment);
        // 씨앗은 도끼를 내려놓은 뒤에야 오른손에 보인다(걸을 땐 오른손에 도끼).
        bool _isAxeDown = EndingCinematicMath.HasReached(_phase, _progress, EndingPhase.Plant, _settings.AxeDownMoment);
        if (_phase >= EndingPhase.Sprout || !_isAxeDown)
        {
            _view.HideSeed();
        }
        else
        {
            Transform _hand = _planter != null ? _planter.BodyAnimation.BodyRightHand : null;
            _view.ShowSeed(EndingCinematicMath.SeedPoint(_isPlanted, _hand, _plant + Vector3.up * SEED_GROUND_HEIGHT));
        }

        float _sprout = _phase < EndingPhase.Sprout ? 0f : _phase == EndingPhase.Sprout ? EndingCinematicMath.SproutScale(_progress) : 1f;
        _view.ShowSprout(_plant, _sprout);
    }

    private void UpdateCamera(EndingPhase _phase, float _progress)
    {
        Vector3 _plant = PlantPoint;
        float _t = _phase < EndingPhase.Ring ? 0f : _phase == EndingPhase.Ring ? Mathf.SmoothStep(0f, 1f, _progress) : 1f;
        Vector3 _position = Vector3.Lerp(EndingStage.CameraStart(_plant, Front, _settings), EndingStage.CameraEnd(_plant, Front, _settings), _t);
        Vector3 _look = Vector3.Lerp(EndingStage.CameraStartLook(_plant, _settings), EndingStage.CameraEndLook(_plant, Front, _settings), _t);
        _view.SetCameraPose(_position, _look);
    }

    private void UpdateRing(EndingPhase _phase, float _progress)
    {
        if (_phase < EndingPhase.Ring || _forest.Grid == null)
        {
            return;
        }

        Bounds _area = _forest.Grid.Area;
        float _end = EndingStage.RingEndRadius(_area, _area.center, _worldTree.Position, _worldTreeSettings.MistRadius);
        float _t = _phase == EndingPhase.Ring ? _progress : 1f;
        _purifier.SetRing(EndingCinematicMath.RingRadius(_t, _end), _t);
    }
}
