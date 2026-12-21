using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 나무가 쓰러지는 타격을 받으면 그 자리에 잎·먼지·부스러기 파티클을, 치명타면 금빛 불꽃을 재생한다.
// IForest.OnTreeHit은 호스트·참가자 모두에게 오므로 모든 화면에서 재생된다. 연출 없는 스냅샷은 이벤트가 없어 재생되지 않는다.
// 파티클은 종류별 ObjectPool로 재사용한다.
public class TreeFellEffectPlayer : MonoBehaviour
{
    [SerializeField] private TreeFellEffect _effect;

    private readonly Dictionary<TreeData, float> _crownHeights = new();
    private IForest _forest;
    private ObjectPool<ParticleSystem> _leafPool;
    private ObjectPool<ParticleSystem> _dustPool;
    private ObjectPool<ParticleSystem> _debrisPool;
    private ObjectPool<ParticleSystem> _critPool;

    // 치명타 불꽃을 띄우는 높이(밑동에서, 도끼가 닿는 몸통 높이)
    private const float CRIT_HEIGHT = 1.2f;

    [Inject]
    public void Construct(IForest _forest)
    {
        this._forest = _forest;
        if (_effect == null)
        {
            Debug.LogWarning("TreeFellEffectPlayer: _effect가 비어 있어 나무 쓰러짐 파티클을 재생하지 않습니다.", this);
            return;
        }

        _leafPool = CreatePool(_effect.LeafPrefab);
        _dustPool = CreatePool(_effect.DustPrefab);
        _debrisPool = CreatePool(_effect.DebrisPrefab);
        _critPool = CreatePool(_effect.CritSparkPrefab);

        _forest.OnTreeHit
            .Where(_hit => _hit.IsFelled)
            .Subscribe(Play)
            .AddTo(this);
        _forest.OnTreeHit
            .Where(_hit => _hit.IsCritical)
            .Subscribe(PlayCrit)
            .AddTo(this);
    }

    // 치명타는 쓰러지지 않아도 맞은 자리(몸통 높이)에 금빛 불꽃을 튀긴다. 한 번에 수백 그루를 치는 후반에는 풀 최대 크기만큼만 띄운다.
    private void PlayCrit(ForestHit _hit)
    {
        if (_critPool == null || _critPool.CountActive >= _effect.PoolMaxSize)
        {
            return;
        }

        Emit(_critPool, _hit.Position + Vector3.up * CRIT_HEIGHT, 1f);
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

    // 한꺼번에 수천 그루가 쓰러지는 후반에는 풀 최대 크기만큼만 띄운다(넘으면 만들고 부수느라 화면이 멈칫한다).
    private void Play(ForestHit _hit)
    {
        if (IsFull(_leafPool) && IsFull(_dustPool) && IsFull(_debrisPool))
        {
            return;
        }

        TreePlacement _placement = _forest.PlacementOf(_hit.Index);
        TreeData _data = _forest.DataFor(_placement);
        Vector3 _basePosition = _hit.Position;
        Vector3 _crownPosition = _basePosition;
        _crownPosition.y += GetCrownHeight(_data) * _placement.Scale;

        EmitIfRoom(_leafPool, _crownPosition, _placement.Scale);
        EmitIfRoom(_dustPool, _basePosition, _placement.Scale);
        EmitIfRoom(_debrisPool, _basePosition, _placement.Scale);
    }

    private bool IsFull(ObjectPool<ParticleSystem> _pool) => _pool == null || _pool.CountActive >= _effect.PoolMaxSize;

    private void EmitIfRoom(ObjectPool<ParticleSystem> _pool, Vector3 _position, float _scale)
    {
        if (!IsFull(_pool))
        {
            Emit(_pool, _position, _scale);
        }
    }

    // 크기 1일 때 밑동에서 잎 높이까지(m). 프리팹 메시 경계의 아래~위 사이 _leafHeightRatio 위치. 종류마다 한 번만 계산한다.
    private float GetCrownHeight(TreeData _data)
    {
        if (_data == null || _data.Prefab == null)
        {
            return 0f;
        }

        if (_crownHeights.TryGetValue(_data, out float _cached))
        {
            return _cached;
        }

        // 프리팹 에셋의 렌더러는 씬에 없어 bounds가 비므로, 메시 경계를 프리팹 루트 기준으로 옮겨 잰다.
        Transform _root = _data.Prefab.transform;
        float _min = float.MaxValue;
        float _max = float.MinValue;
        foreach (MeshFilter _filter in _data.Prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if (_filter.sharedMesh == null)
            {
                continue;
            }

            Matrix4x4 _toRoot = _root.worldToLocalMatrix * _filter.transform.localToWorldMatrix;
            Bounds _bounds = _filter.sharedMesh.bounds;
            for (int _corner = 0; _corner < 8; _corner++)
            {
                Vector3 _point = _bounds.center + Vector3.Scale(_bounds.extents, new Vector3(
                    (_corner & 1) == 0 ? -1f : 1f, (_corner & 2) == 0 ? -1f : 1f, (_corner & 4) == 0 ? -1f : 1f));
                float _y = _toRoot.MultiplyPoint3x4(_point).y;
                _min = Mathf.Min(_min, _y);
                _max = Mathf.Max(_max, _y);
            }
        }

        float _height = _min <= _max ? Mathf.Lerp(_min, _max, _effect.LeafHeightRatio) : 0f;
        _crownHeights[_data] = _height;
        return _height;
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
