using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Pool;

// 도끼 던지기(Axe Throw). 휘두르기 판정 뒤 확률로 도끼가 정면으로 날아갔다가 주인에게 돌아온다(서버).
// 가는 길·오는 길에서 각각 대상마다 한 번씩 때린다. 한 플레이어가 동시에 날릴 수 있는 도끼는 하나.
public sealed class AxeThrowSkill : ISwingSkill, IDisposable
{
    // 눈 앞 이만큼에서 날아가기 시작한다.
    private const float START_FORWARD = 0.5f;
    // 돌아올 자리: 주인 발밑에서 이만큼 위(손 높이).
    private const float RETURN_HEIGHT = 1.2f;

    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly ServerHitDealer _dealer;
    private readonly SkillEffects _effects;
    private readonly NetworkManager _networkManager;
    private readonly DamageableQuery _query = new();
    private readonly List<IDamageable> _targets = new();
    private readonly List<int> _treeTargets = new();
    private readonly IForest _forest;
    private readonly HashSet<ulong> _flying = new();
    private readonly CancellationTokenSource _cts = new();

    public AxeThrowSkill(IStatService _stats, PlayerStatsData _data, ServerHitDealer _dealer, SkillEffects _effects, NetworkManager _networkManager, IForest _forest)
    {
        this._stats = _stats;
        this._data = _data;
        this._dealer = _dealer;
        this._effects = _effects;
        this._networkManager = _networkManager;
        this._forest = _forest;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (_flying.Contains(_context.OwnerClientId) || !ChanceRoll.Hit(_stats.Evaluate(StatType.AxeThrowChance, 0f), UnityEngine.Random.value))
        {
            return;
        }

        Vector3 _flat = _context.Forward;
        _flat.y = 0f;
        if (_flat.sqrMagnitude < 0.0001f)
        {
            return;
        }

        _flat.Normalize();
        Vector3 _start = _context.Eye + _flat * START_FORWARD;
        Vector3 _far = _start + _flat * _data.AxeThrowRange;
        float _duration = _data.AxeThrowDuration;

        _flying.Add(_context.OwnerClientId);
        float _radius = ThrownAxeSize.Radius(_data.AxeThrowRadius, _stats.Evaluate(StatType.AttackRadius, _data.AttackRadius));
        _effects.PlayAxeThrow(_context.OwnerClientId, _start, _far, _duration, ThrownAxeSize.Scale(_data.AxeThrowRadius, _radius, _data.AxeThrowMaxScale));
        FlyAsync(_context.OwnerClientId, _start, _far, _duration, _radius, _context.Damage, _context.CritChance, _context.CritMultiplier, _cts.Token).Forget();
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }

    private async UniTaskVoid FlyAsync(ulong _owner, Vector3 _start, Vector3 _far, float _duration, float _radius, int _damage, float _critChance, float _critMultiplier, CancellationToken _token)
    {
        // 가는 길과 돌아오는 길에서 각각 한 번씩만 때린다(나무는 번호, 그 밖의 대상은 오브젝트로 거른다).
        HashSet<int> _treesOut = HashSetPool<int>.Get();
        HashSet<int> _treesBack = HashSetPool<int>.Get();
        HashSet<IDamageable> _hitOut = HashSetPool<IDamageable>.Get();
        HashSet<IDamageable> _hitBack = HashSetPool<IDamageable>.Get();
        try
        {
            float _elapsed = 0f;
            while (_elapsed < _duration)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, _token);
                _elapsed += Time.deltaTime;
                float _t = Mathf.Clamp01(_elapsed / _duration);
                Vector3 _position = ThrownAxePath.Position(_start, _far, ReturnPoint(_owner, _start), _t);
                bool _isReturning = ThrownAxePath.IsReturning(_t);

                HashSet<int> _treeSet = _isReturning ? _treesBack : _treesOut;
                _forest.QueryHittable(_position, _radius, _treeTargets);
                foreach (int _index in _treeTargets)
                {
                    if (_treeSet.Add(_index))
                    {
                        _dealer.DealTree(_owner, _index, _damage, _critChance, _critMultiplier);
                    }
                }

                _treeTargets.Clear();

                HashSet<IDamageable> _hitSet = _isReturning ? _hitBack : _hitOut;
                _query.Collect(_position, _radius, _targets);
                foreach (IDamageable _target in _targets)
                {
                    if (_hitSet.Add(_target))
                    {
                        _dealer.Deal(_target, _damage, _critChance, _critMultiplier, _position);
                    }
                }

                _targets.Clear();
            }
        }
        finally
        {
            _flying.Remove(_owner);
            HashSetPool<int>.Release(_treesOut);
            HashSetPool<int>.Release(_treesBack);
            HashSetPool<IDamageable>.Release(_hitOut);
            HashSetPool<IDamageable>.Release(_hitBack);
        }
    }

    // 주인이 나갔으면 시작점으로 돌아온다.
    private Vector3 ReturnPoint(ulong _owner, Vector3 _fallback)
    {
        NetworkObject _player = _networkManager != null && _networkManager.SpawnManager != null
            ? _networkManager.SpawnManager.GetPlayerNetworkObject(_owner)
            : null;
        return _player != null ? _player.transform.position + Vector3.up * RETURN_HEIGHT : _fallback;
    }
}
