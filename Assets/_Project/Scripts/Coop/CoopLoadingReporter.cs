using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using VContainer.Unity;

// 협동 씬이 준비됐다고 로딩 화면에 알린다(씬 entry point): 내 플레이어가 생기고, 숲이 서버와 맞춰지고, 내 둘레 나무가 다 보이면.
// 나무까지 보이면 닫기 전에 연출(IEffectWarmup)을 한 번씩 그려 둔다. 처음 휘두르거나 스킬을 쓸 때 끊기지 않게 한다.
public sealed class CoopLoadingReporter : IStartable, IDisposable
{
    private readonly ILoadingReporter _reporter;
    private readonly ILocalPlayer _localPlayer;
    private readonly IForestSync _forestSync;
    /// <summary>미리 그린 연출이 다 사라질 때까지 로딩 화면을 덮어 두는 시간(초).</summary>
    public const float WARM_SECONDS = 1.3f;
    // 미리 그리는 자리: 카메라 앞 거리(m)
    private const float WARM_DISTANCE = 6f;

    private readonly INearTrees _nearTrees;
    private readonly IReadOnlyList<IEffectWarmup> _warmups;
    private readonly CancellationTokenSource _cts = new();
    private readonly CompositeDisposable _disposables = new();

    public CoopLoadingReporter(ILoadingReporter _reporter, ILocalPlayer _localPlayer, IForestSync _forestSync, INearTrees _nearTrees, IReadOnlyList<IEffectWarmup> _warmups)
    {
        this._reporter = _reporter;
        this._localPlayer = _localPlayer;
        this._forestSync = _forestSync;
        this._nearTrees = _nearTrees;
        this._warmups = _warmups;
    }

    public void Start()
    {
        _localPlayer.Player.Where(_player => _player != null).Take(1)
            .Subscribe(_ => _reporter.ReportPlayerReady()).AddTo(_disposables);
        // 나무는 내 플레이어 둘레에서 꺼내므로 둘 다 온 뒤에 기다린다.
        _localPlayer.Player.CombineLatest(_forestSync.IsSynced, (_player, _isSynced) => _player != null && _isSynced)
            .Where(_isReady => _isReady).Take(1)
            .Subscribe(_ => ReportForestAsync(_cts.Token).Forget()).AddTo(_disposables);
    }

    private async UniTaskVoid ReportForestAsync(CancellationToken _token)
    {
        await _nearTrees.WaitShownAsync(_token);
        await WarmEffectsAsync(_token);
        _reporter.ReportForestReady();
    }

    private async UniTask WarmEffectsAsync(CancellationToken _token)
    {
        CoopPlayer _player = _localPlayer.Player.CurrentValue;
        if (_warmups.Count == 0 || _player == null || _player.Camera == null)
        {
            return;
        }

        Vector3 _forward = Vector3.ProjectOnPlane(_player.Camera.transform.forward, Vector3.up).normalized;
        Vector3 _point = _player.transform.position + _forward * WARM_DISTANCE;
        WarmAll(_warmups, _point, _forward);
        // 연출과 같은 시계(DeltaTime)로 잰다. 실제 시간으로 재면 처음 그리느라 끊긴 만큼 먼저 지나가 연출이 남은 채 화면이 열린다.
        await UniTask.Delay(TimeSpan.FromSeconds(WARM_SECONDS), DelayType.DeltaTime, cancellationToken: _token);
        EndWarmAll(_warmups);
    }

    /// <summary>아직 남은 연출을 치운다. 하나가 오류를 내도 나머지는 계속한다.</summary>
    public static void EndWarmAll(IReadOnlyList<IEffectWarmup> _warmups)
    {
        foreach (IEffectWarmup _warmup in _warmups)
        {
            try
            {
                _warmup.EndWarm();
            }
            catch (Exception _e)
            {
                Debug.LogException(_e);
            }
        }
    }

    /// <summary>연출을 한 번씩 그려 둔다. 하나가 오류를 내도 나머지는 계속한다.</summary>
    public static void WarmAll(IReadOnlyList<IEffectWarmup> _warmups, Vector3 _point, Vector3 _forward)
    {
        foreach (IEffectWarmup _warmup in _warmups)
        {
            // 연출 하나가 잘못돼도 로딩 화면은 닫혀야 한다.
            try
            {
                _warmup.Warm(_point, _forward);
            }
            catch (Exception _e)
            {
                Debug.LogException(_e);
            }
        }
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _cts.Cancel();
        _cts.Dispose();
    }
}
