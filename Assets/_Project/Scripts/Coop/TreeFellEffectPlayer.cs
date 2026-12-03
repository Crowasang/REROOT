using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 나무가 쓰러지는 타격을 받으면 그 자리에 잎·먼지·부스러기 파티클을 재생한다.
// IForest.OnTreeHit은 호스트·참가자 모두에게 오므로 모든 화면에서 재생된다. 연출 없는 스냅샷은 이벤트가 없어 재생되지 않는다.
// 파티클은 종류별 ObjectPool로 재사용한다.
public class TreeFellEffectPlayer : MonoBehaviour
{
    [SerializeField] private TreeFellEffect _effect;

    private readonly List<Renderer> _rendererBuffer = new();
    private ObjectPool<ParticleSystem> _leafPool;
    private ObjectPool<ParticleSystem> _dustPool;
    private ObjectPool<ParticleSystem> _debrisPool;

    [Inject]
    public void Construct(IForest _forest)
    {
        if (_effect == null)
        {
            Debug.LogWarning("TreeFellEffectPlayer: _effect가 비어 있어 나무 쓰러짐 파티클을 재생하지 않습니다.", this);
            return;
        }

        _leafPool = CreatePool(_effect.LeafPrefab);
        _dustPool = CreatePool(_effect.DustPrefab);
        _debrisPool = CreatePool(_effect.DebrisPrefab);

        _forest.OnTreeHit
            .Where(_tree => _tree.IsFelled)
            .Subscribe(Play)
            .AddTo(this);
    }

    private ObjectPool<ParticleSystem> CreatePool(ParticleSystem _prefab)
    {
        if (_prefab == null)
        {
            return null;
        }

        return new ObjectPool<ParticleSystem>(
            () => Instantiate(_prefab, transform),
            _particles => _particles.gameObject.SetActive(true),
            _particles =>
            {
                _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particles.gameObject.SetActive(false);
            },
            _particles => Destroy(_particles.gameObject),
            false, _effect.PoolDefaultCapacity, _effect.PoolMaxSize);
    }

    private void Play(Trees _tree)
    {
        Vector3 _basePosition = _tree.transform.position;
        Vector3 _crownPosition = _basePosition;
        _crownPosition.y = GetCrownHeight(_tree);

        Emit(_leafPool, _crownPosition, _tree.transform.lossyScale.x);
        Emit(_dustPool, _basePosition, _tree.transform.lossyScale.x);
        Emit(_debrisPool, _basePosition, _tree.transform.lossyScale.x);
    }

    // 렌더러 bounds의 아래~위 사이에서 _leafHeightRatio 위치의 월드 높이
    private float GetCrownHeight(Trees _tree)
    {
        _tree.GetComponentsInChildren(_rendererBuffer);
        if (_rendererBuffer.Count == 0)
        {
            return _tree.transform.position.y;
        }

        Bounds _bounds = _rendererBuffer[0].bounds;
        for (int _i = 1; _i < _rendererBuffer.Count; _i++)
        {
            _bounds.Encapsulate(_rendererBuffer[_i].bounds);
        }

        _rendererBuffer.Clear();
        return Mathf.Lerp(_bounds.min.y, _bounds.max.y, _effect.LeafHeightRatio);
    }

    private void Emit(ObjectPool<ParticleSystem> _pool, Vector3 _position, float _scale)
    {
        if (_pool == null)
        {
            return;
        }

        ParticleSystem _particles = _pool.Get();
        _particles.transform.SetPositionAndRotation(_position, Quaternion.identity);
        _particles.transform.localScale = Vector3.one * _scale;
        _particles.Play(true);
        ReleaseLaterAsync(_pool, _particles, destroyCancellationToken).Forget();
    }

    private async UniTaskVoid ReleaseLaterAsync(ObjectPool<ParticleSystem> _pool, ParticleSystem _particles, CancellationToken _token)
    {
        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(_effect.ParticleLifetime), cancellationToken: _token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (_particles != null)
        {
            _pool.Release(_particles);
        }
    }
}
