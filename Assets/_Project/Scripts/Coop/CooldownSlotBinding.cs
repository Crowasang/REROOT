using System;
using R3;
using Unity.Netcode;

// HUD 스킬 칸과 내 플레이어의 쿨타임 스킬을 잇는다(순간이동 Q, 정화의 물결 R이 같이 쓴다).
// 열렸을 때만 보이고, 쿨타임 동안 서버 시각으로 덮개 비율과 남은 초를 다시 센다. 쓸 수 있게 되면 다시 세지 않는다.
public sealed class CooldownSlotBinding
{
    // 덮개가 부드럽게 줄어들 만큼 자주 다시 센다.
    private const double REFRESH_SECONDS = 0.05d;

    private readonly NetworkManager _networkManager;

    private CooldownSlotBinding(NetworkManager _networkManager)
    {
        this._networkManager = _networkManager;
    }

    /// <summary>_select: 플레이어에서 이 칸의 스킬을 고른다(없으면 null, 칸을 숨긴다).</summary>
    public static IDisposable Bind(IWarpSlotView _view, ILocalPlayer _localPlayer, Func<CoopPlayer, ICooldownSkill> _select, NetworkManager _networkManager)
    {
        CooldownSlotBinding _binding = new(_networkManager);
        _view.SetWarp(false, 0, 0f);
        return _localPlayer.Player
            .Select(_player => _player != null ? _select(_player) : null)
            .Select(_skill => _skill == null
                ? Observable.Return((false, 0d))
                : _skill.IsUnlockedView.CombineLatest(_skill.ReadyAtView, (_unlocked, _readyAt) => (_unlocked, _readyAt)))
            .Switch()
            .Select(_skill => _skill.Item1 ? _binding.Countdown(_skill.Item2) : Observable.Return((false, 0, 0f)))
            .Switch()
            .Subscribe(_state => _view.SetWarp(_state.Item1, _state.Item2, _state.Item3));
    }

    // 쿨타임 길이는 쓸 수 있게 되는 시각이 바뀐 순간의 남은 시간으로 잡는다(쿨타임 중에 들어와도 그때부터 줄어든다).
    private Observable<(bool, int, float)> Countdown(double _readyAt)
    {
        return Observable.Defer(() =>
        {
            double _duration = _readyAt - Now();
            return Observable.Interval(TimeSpan.FromSeconds(REFRESH_SECONDS)).Prepend(Unit.Default)
                .Select(_ => (true, SecondsLeft(_readyAt), WarpSlotMath.Shade(Now(), _readyAt, _duration)))
                .TakeWhile(_state => _state.Item3 > 0f)
                .Append((true, 0, 0f));
        });
    }

    private int SecondsLeft(double _readyAt)
    {
        return Math.Max(0, (int)Math.Ceiling(_readyAt - Now()));
    }

    private double Now()
    {
        return _networkManager != null && _networkManager.IsListening ? _networkManager.ServerTime.Time : 0d;
    }
}
