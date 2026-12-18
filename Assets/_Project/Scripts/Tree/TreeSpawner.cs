using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using VContainer;

// 근처 나무 담당. 숲(IForest)은 번호로만 돌아가고, 이 컴포넌트는 보는 위치 둘레(NearRadius)의 서 있는 나무만
// 풀 오브젝트로 꺼내 맞음 흔들림·쓰러짐 연출과 길 막기를 맡긴다. 그 너머는 인스턴싱(ForestInstanceRenderer)이 그린다.
// 보는 위치는 내 플레이어, 없으면 로비 카메라다. 다른 칸으로 옮겼거나 숲이 바뀌었을 때만 근처 나무를 다시 고른다.
public class TreeSpawner : MonoBehaviour, INearTrees
{
    // 꺼낸 나무가 실제로 한 번 그려질 때까지 기다리는 프레임 수
    private const int SHOWN_FRAMES = 2;

    [SerializeField] private Transform _treeRoot;

    [Tooltip("쓰러짐 연출. 비우면 기존 연출(회색으로 물들고 사라짐), 넣으면 제자리에서 와르르 무너진다.")]
    [SerializeField] private TreeFellEffect _fellEffect;

    [Header("풀")]
    [SerializeField] private int _poolDefaultCapacity = 600;
    [SerializeField] private int _poolMaxSize = 1000;

    // 지금 오브젝트로 서 있는 근처 나무(번호 → 오브젝트). 쓰러지는 중인 나무는 빠진다.
    private readonly Dictionary<int, Trees> _active = new();
    // 근처에 있어야 할 서 있는 나무
    private readonly HashSet<int> _wanted = new();
    // 아직 못 꺼낸 나무. 먼 것부터 쌓아 끝(가까운 것)부터 꺼낸다.
    private readonly List<int> _pending = new();
    private readonly List<int> _releaseBuffer = new();
    private readonly Subject<int> _onNearSetChanged = new();

    private IForest _forest;
    private ForestRenderSettings _render;
    private ILocalPlayer _localPlayer;
    private LobbyCamera _lobbyCamera;
    private TreePool _pool;
    private PurifyMaterials _purify;
    private Vector2Int _lastCell;
    private bool _isDirty = true;
    // 근처 밖에서 쓰러짐 연출 중인 나무 수
    private int _fallingFar;

    /// <summary>지금 오브젝트로 보이는 근처 나무 번호. 인스턴싱이 같은 나무를 두 번 그리지 않도록 쓴다.</summary>
    public IReadOnlyCollection<int> NearIndices => _active.Keys;

    /// <summary>근처 오브젝트 집합에 들어오거나 빠진 나무 번호(꺼냄·돌려줌·쓰러짐). 인스턴싱은 그 나무의 칸만 다시 만든다.</summary>
    public Observable<int> OnNearSetChanged => _onNearSetChanged;

    private void Awake()
    {
        Transform _root = _treeRoot != null ? _treeRoot : transform;
        // 풀은 Construct 전에 만들어지지만 나무는 Construct 뒤에만 꺼내므로, 처음 만들 때 정화 재질을 끼운다.
        _pool = new TreePool(_root, _poolDefaultCapacity, _poolMaxSize, _tree => _purify?.Apply(_tree.gameObject));
    }

    [Inject]
    public void Construct(IForest _forest, ForestRenderSettings _render, ILocalPlayer _localPlayer, LobbyCamera _lobbyCamera, PurifyMaterials _purify)
    {
        this._forest = _forest;
        this._render = _render;
        this._localPlayer = _localPlayer;
        this._lobbyCamera = _lobbyCamera;
        this._purify = _purify;

        _forest.OnSpawned.Subscribe(_ => HandleForestSpawned()).AddTo(this);
        _forest.OnTreeHit.Subscribe(HandleTreeHit).AddTo(this);

        Observable.Interval(TimeSpan.FromSeconds(_render.NearCheckSeconds))
            .Subscribe(_ => CheckViewer())
            .AddTo(this);

        // 꺼낼 나무가 쌓였을 때만 한 프레임에 정해진 수씩 꺼낸다.
        Observable.EveryUpdate()
            .Where(_ => _pending.Count > 0)
            .Subscribe(_ => SpawnPending())
            .AddTo(this);
    }

    private void OnDestroy()
    {
        _onNearSetChanged.Dispose();
    }

    private Vector3 ViewerPosition()
    {
        CoopPlayer _player = _localPlayer?.Player.CurrentValue;
        if (_player != null)
        {
            return _player.transform.position;
        }

        return _lobbyCamera != null ? _lobbyCamera.transform.position : transform.position;
    }

    private void HandleForestSpawned()
    {
        // 새 숲(스냅샷·처음부터): 지금 꺼내 둔 나무는 번호가 다른 나무일 수 있으므로 모두 돌려주고 다시 고른다.
        foreach (Trees _tree in _active.Values)
        {
            _pool.Release(_tree);
        }

        _active.Clear();
        _wanted.Clear();
        _pending.Clear();
        // 인스턴싱은 새 숲이 깔리면 칸 목록을 모두 버리므로 따로 알리지 않는다.
        _isDirty = true;
        CheckViewer();
    }

    private void CheckViewer()
    {
        if (_forest.Stage == null)
        {
            return;
        }

        Vector3 _viewer = ViewerPosition();
        float _spacing = _forest.Grid.Spacing;
        Vector2Int _cell = new(Mathf.FloorToInt(_viewer.x / _spacing), Mathf.FloorToInt(_viewer.z / _spacing));
        if (!_isDirty && _cell == _lastCell)
        {
            return;
        }

        _isDirty = false;
        _lastCell = _cell;
        Refresh(_viewer);
    }

    private void Refresh(Vector3 _viewer)
    {
        NearSet.Compute(_forest.Grid, _forest.State, _viewer, _render.NearRadius, _wanted);

        // 멀어진 나무는 풀로 돌려준다.
        foreach (KeyValuePair<int, Trees> _entry in _active)
        {
            if (!_wanted.Contains(_entry.Key))
            {
                _releaseBuffer.Add(_entry.Key);
            }
        }

        foreach (int _index in _releaseBuffer)
        {
            _pool.Release(_active[_index]);
            _active.Remove(_index);
            _onNearSetChanged.OnNext(_index);
        }

        _releaseBuffer.Clear();

        // 새로 들어온 나무는 가까운 것부터 꺼내도록 먼 것부터 쌓는다.
        _pending.Clear();
        foreach (int _index in _wanted)
        {
            if (!_active.ContainsKey(_index))
            {
                _pending.Add(_index);
            }
        }

        Vector2 _flat = new(_viewer.x, _viewer.z);
        ForestGrid _grid = _forest.Grid;
        _pending.Sort((_a, _b) => (_grid.CellCenter(_b) - _flat).sqrMagnitude.CompareTo((_grid.CellCenter(_a) - _flat).sqrMagnitude));
    }

    private void SpawnPending()
    {
        int _budget = _render.NearSpawnPerFrame;
        while (_budget > 0 && _pending.Count > 0)
        {
            int _index = _pending[^1];
            _pending.RemoveAt(_pending.Count - 1);
            if (!_wanted.Contains(_index) || _active.ContainsKey(_index) || !_forest.IsStanding(_index))
            {
                continue;
            }

            TreePlacement _placement = _forest.PlacementOf(_index);
            TreeData _data = _forest.DataFor(_placement);
            if (_data == null || _data.Prefab == null)
            {
                continue;
            }

            Trees _tree = _pool.Get(_data);
            _tree.transform.SetPositionAndRotation(_placement.Position, Quaternion.Euler(0f, _placement.Yaw, 0f));
            _tree.transform.localScale = Vector3.one * _placement.Scale;
            _tree.SetFellEffect(_fellEffect);
            int _maxHp = _forest.MaxHpOf(_index);
            _tree.Bind(_index, _data, _forest.State.GetHp(_index, _maxHp), _maxHp);
            _active[_index] = _tree;
            _onNearSetChanged.OnNext(_index);
            _budget--;
        }
    }

    public async UniTask WaitShownAsync(CancellationToken _token)
    {
        // 다음 확인 주기를 기다리지 않고 지금 플레이어 자리 둘레를 바로 고른다.
        CheckViewer();
        await UniTask.WaitUntil(() => _pending.Count == 0, cancellationToken: _token);
        await UniTask.DelayFrame(SHOWN_FRAMES, cancellationToken: _token);
#if UNITY_EDITOR
        // 에디터는 처음 쓰는 셰이더를 뒤에서 준비하는 동안 하늘색으로 그린다(빌드에는 없음). 그동안 로딩 화면이 가린다.
        await UniTask.WaitUntil(() => !UnityEditor.ShaderUtil.anythingCompiling, cancellationToken: _token);
#endif
    }

    /// <summary>이 번호의 나무가 지금 근처 오브젝트로 서 있으면 true.</summary>
    public bool IsNear(int _index)
    {
        return _active.ContainsKey(_index);
    }

    private void HandleTreeHit(ForestHit _hit)
    {
        if (!_active.TryGetValue(_hit.Index, out Trees _tree))
        {
            if (_hit.IsFelled)
            {
                PlayFarFall(_hit);
            }

            return;
        }

        if (!_hit.IsFelled)
        {
            _tree.PlayHit(_hit.Damage);
            return;
        }

        // 쓰러진 나무는 근처 집합에서 빼고, 연출이 끝나면 풀로 돌려준다.
        _active.Remove(_hit.Index);
        _wanted.Remove(_hit.Index);
        _onNearSetChanged.OnNext(_hit.Index);
        FallThenReleaseAsync(_tree, destroyCancellationToken).Forget();
    }

    // 근처 밖이지만 보이는 거리 안에서 쓰러진 나무(번개·팀원): 풀에서 잠깐 꺼내 쓰러짐만 보여 주고 돌려준다.
    private void PlayFarFall(ForestHit _hit)
    {
        if (_fallingFar >= _render.FallAnimationPoolMax)
        {
            return;
        }

        Vector3 _offset = _hit.Position - ViewerPosition();
        _offset.y = 0f;
        if (_offset.sqrMagnitude > _render.ViewDistance * _render.ViewDistance)
        {
            return;
        }

        TreePlacement _placement = _forest.PlacementOf(_hit.Index);
        TreeData _data = _forest.DataFor(_placement);
        if (_data == null || _data.Prefab == null)
        {
            return;
        }

        Trees _tree = _pool.Get(_data);
        _tree.transform.SetPositionAndRotation(_placement.Position, Quaternion.Euler(0f, _placement.Yaw, 0f));
        _tree.transform.localScale = Vector3.one * _placement.Scale;
        _tree.SetFellEffect(_fellEffect);
        _tree.Bind(_hit.Index, _data, 1);
        _fallingFar++;
        FallThenReleaseAsync(_tree, destroyCancellationToken, true).Forget();
    }

    private async UniTaskVoid FallThenReleaseAsync(Trees _tree, CancellationToken _token, bool _isFar = false)
    {
        try
        {
            await _tree.PlayFallAsync(_token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (_isFar)
            {
                _fallingFar--;
            }
        }

        if (_tree != null)
        {
            _pool.Release(_tree);
        }
    }
}
