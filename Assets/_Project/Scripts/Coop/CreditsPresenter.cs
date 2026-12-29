using System;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 엔딩 크레딧(모든 컴퓨터). 판이 Planting인 동안 서버 시각으로 연출 시간표를 보고, Credits 단계면 크레딧을 올린다.
// - 크레딧이 시작되면 ESC 메뉴를 막고(ESC = 건너뛰기 표), 호스트는 걸린 시간을 멈춰 "엔딩을 봄"으로 저장되게 한다.
// - 오른쪽 아래에 표 수/접속자 수. 접속자가 모두 표를 내면 호스트가 바로 판을 끝낸다(엔딩 창은 EndingPresenter).
// - 판이 Planting을 벗어나면(엔딩, 개발 메뉴 되돌리기) 숨기고 메뉴 막기를 푼다.
public sealed class CreditsPresenter : IStartable, IDisposable, ICreditsRoll, IEffectWarmup
{
    // 줄 묶음이 화면 가운데에 오는 자리(미리 그릴 때)
    private const float WARM_SCROLL = 0.5f;

    private readonly ICreditsView _view;
    private readonly ICoopRun _run;
    private readonly CoopRunSync _runSync;
    private readonly NetworkManager _networkManager;
    private readonly ICoopCursor _cursor;
    private readonly ICreditsSkip _skip;
    private readonly EndingSettings _settings;
    private readonly EndingTimeline _timeline;
    private readonly ReactiveProperty<bool> _isRolling = new(false);
    private readonly CompositeDisposable _disposables = new();

    private IDisposable _frame;
    private bool _hasBegunCredits;
    private bool _hasRequestedEnd;

    public CreditsPresenter(ICreditsView _view, ICoopRun _run, CoopRunSync _runSync, NetworkManager _networkManager,
        ICoopCursor _cursor, ICreditsSkip _skip, EndingSettings _settings)
    {
        this._view = _view;
        this._run = _run;
        this._runSync = _runSync;
        this._networkManager = _networkManager;
        this._cursor = _cursor;
        this._skip = _skip;
        this._settings = _settings;
        _timeline = new EndingTimeline(_settings);
    }

    public ReadOnlyReactiveProperty<bool> IsRolling => _isRolling;

    public void Start()
    {
        _view.Hide();
        _run.State.Subscribe(HandleState).AddTo(_disposables);
        _cursor.OnBlockedEscape.Where(_ => _isRolling.Value).Subscribe(_ => _skip.RequestSkip()).AddTo(_disposables);
    }

    /// <summary>로딩 화면 뒤에서 크레딧을 한 번 그린다. 안 하면 크레딧이 켜지는 순간 글자를 한꺼번에 만드느라 끊긴다.</summary>
    public void Warm(Vector3 _point, Vector3 _forward)
    {
        _view.Show();
        _view.SetScroll(WARM_SCROLL);
    }

    public void EndWarm()
    {
        // 크레딧 도중에 들어온 사람은 그 사이 진짜로 켜졌으니 그대로 둔다.
        if (!_isRolling.Value)
        {
            _view.Hide();
        }
    }

    public void Dispose()
    {
        // 씬이 내려가는 중이라 뷰·표 오브젝트는 이미 파괴됐을 수 있다. 매 프레임 구독만 끊는다.
        _frame?.Dispose();
        _frame = null;
        _disposables.Dispose();
        _isRolling.Dispose();
    }

    private void HandleState(CoopRunState _state)
    {
        if (_state == CoopRunState.Planting)
        {
            Begin();
        }
        else
        {
            Stop();
        }
    }

    private void Begin()
    {
        if (_frame != null)
        {
            return;
        }

        _hasBegunCredits = false;
        _hasRequestedEnd = false;
        _skip.ServerReset();
        _frame = Observable.EveryUpdate().Subscribe(_ => Tick());
    }

    private void Stop()
    {
        _frame?.Dispose();
        _frame = null;
        _view.Hide();
        _cursor.SetMenuBlocked(false);
        _skip.ServerReset();
        _isRolling.Value = false;
    }

    private void Tick()
    {
        if (_networkManager == null || !_networkManager.IsListening)
        {
            return;
        }

        double _elapsed = _networkManager.ServerTime.Time - _run.PlantStartTime.CurrentValue;
        EndingPhase _phase = _timeline.PhaseAt(_elapsed);
        if (_phase < EndingPhase.Credits)
        {
            return;
        }

        if (!_hasBegunCredits)
        {
            BeginCredits();
        }

        _view.SetScroll(CreditsRules.IsRolling(_phase)
            ? CreditsRules.ScrollProgress(_timeline.ProgressAt(_elapsed), _settings.CreditsSeconds, _settings.CreditsHoldSeconds)
            : 1f);
        _view.SetSkipCount(_skip.Votes.CurrentValue, _skip.Players.CurrentValue);

        if (_runSync.IsServer && !_hasRequestedEnd && CreditsRules.ShouldEndEarly(_phase, _skip.IsAllVoted))
        {
            _hasRequestedEnd = true;
            _runSync.ServerEnd();
        }
    }

    private void BeginCredits()
    {
        _hasBegunCredits = true;
        _view.Show();
        _cursor.SetMenuBlocked(true);
        _isRolling.Value = true;
        if (_runSync.IsServer)
        {
            _runSync.ServerBeginCredits();
        }
    }
}
