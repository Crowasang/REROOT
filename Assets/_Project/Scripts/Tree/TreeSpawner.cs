using System.Collections.Generic;
using R3;
using UnityEngine;

// 숲(IForest)의 구현. 자리 계산은 ForestLayout, 오브젝트 재사용은 TreePool에 맡기고
// 이 클래스는 세션마다 숲을 깔고 치우며 쓰러진 나무를 알리는 일만 한다.
public class TreeSpawner : MonoBehaviour, IForest
{
    [Tooltip("나무를 깔 영역. 바닥(XZ) 크기만 쓴다.")]
    [SerializeField] private BoxCollider _spawnArea;
    [SerializeField] private Transform _treeRoot;

    [Header("배치")]
    [Tooltip("나무 밑동 사이의 격자 간격. 간격 - 밑동 지름이 플레이어 폭보다 작아야 베지 않고는 지나갈 수 없다.")]
    [SerializeField] private float _spacing = 1f;
    [Tooltip("격자 위치에서 무작위로 흔드는 거리. 0이면 고르게 놓인다.")]
    [SerializeField] private float _positionJitter = 0f;
    [Tooltip("나무마다 Y축으로 무작위 회전. 같은 모델이 반복돼 보이는 것을 줄인다.")]
    [SerializeField] private bool _randomYaw = true;

    [Header("비워 둘 곳")]
    [Tooltip("이 지점 주변에는 나무를 놓지 않는다. 플레이어 스폰 지점을 넣는다.")]
    [SerializeField] private Transform _keepClearPoint;
    [SerializeField] private float _keepClearRadius = 1.5f;

    [Tooltip("놓을 때 나무 전체에 곱하는 크기. 1이면 원래 크기.")]
    [SerializeField] private float _treeScale = 1f;

    [Tooltip("쓰러짐 연출. 비우면 기존 연출(회색으로 물들고 사라짐), 넣으면 제자리에서 와르르 무너진다.")]
    [SerializeField] private TreeFellEffect _fellEffect;

    [Header("풀")]
    [SerializeField] private int _poolDefaultCapacity = 1100;
    [SerializeField] private int _poolMaxSize = 1500;

    private readonly List<Trees> _spawnedTrees = new();
    // 깔린 순서대로의 번호표. 쓰러진 나무 자리는 null로 남아 번호가 밀리지 않는다.
    private readonly List<Trees> _byIndex = new();
    private readonly Dictionary<Trees, int> _indexLookup = new();
    private readonly List<Pose> _poses = new();
    private readonly Subject<Trees> _onTreeHit = new();
    private readonly Subject<Trees> _onTreeFelled = new();
    private readonly Subject<Unit> _onCleared = new();
    private TreePool _pool;

    public int RemainingCount => _spawnedTrees.Count;
    public int SpawnedCount => _byIndex.Count;
    public Observable<Trees> OnTreeHit => _onTreeHit;
    public Observable<Trees> OnTreeFelled => _onTreeFelled;
    public Observable<Unit> OnCleared => _onCleared;

    private void Awake()
    {
        Transform _root = _treeRoot != null ? _treeRoot : transform;

        // 인스턴스는 재사용되므로 처음 만들 때 한 번만 구독한다.
        _pool = new TreePool(_root, _poolDefaultCapacity, _poolMaxSize, _tree =>
        {
            _tree.OnHit.Subscribe(_onTreeHit.OnNext).AddTo(_tree);
            _tree.OnFelled.Subscribe(HandleTreeFelled).AddTo(_tree);
        });
    }

    private void OnDestroy()
    {
        _onTreeHit.Dispose();
        _onTreeFelled.Dispose();
        _onCleared.Dispose();
    }

    public void Spawn(StageData _stage)
    {
        // 배치와 경계 굴곡이 세션마다 달라지도록 seed를 새로 뽑는다.
        Spawn(_stage, Random.Range(0, int.MaxValue));
    }

    public int IndexOf(Trees _tree)
    {
        return _tree != null && _indexLookup.TryGetValue(_tree, out int _index) ? _index : -1;
    }

    public Trees GetAt(int _index)
    {
        return _index >= 0 && _index < _byIndex.Count ? _byIndex[_index] : null;
    }

    public void Spawn(StageData _stage, int _seed)
    {
        Clear();

        Vector3? _clearCenter = _keepClearPoint != null ? _keepClearPoint.position : null;
        ForestLayout.FillGrid(_poses, _spawnArea.bounds, _spacing, _positionJitter, _randomYaw, _clearCenter, _keepClearRadius,
            new System.Random(_seed));

        // 가운데는 첫 번째 나무, 바깥 테두리 구역은 두 번째 나무. 경계 굴곡도 같은 seed에서 만든다.
        Bounds _area = _spawnArea.bounds;
        foreach (Pose _pose in _poses)
        {
            bool _isSecondary = StageTreePicker.IsSecondary(_pose.position, _area, _stage.SecondaryRatio, _stage.BorderWobble, _seed);
            TreeData _data = _isSecondary ? _stage.SecondaryTree : _stage.PrimaryTree;
            Trees _tree = _pool.Get(_data);
            _tree.transform.SetPositionAndRotation(_pose.position, _pose.rotation);
            _tree.transform.localScale = Vector3.one * _treeScale;
            _tree.SetFellEffect(_fellEffect);
            _indexLookup[_tree] = _byIndex.Count;
            _byIndex.Add(_tree);
            _spawnedTrees.Add(_tree);
        }
    }

    public void SetHealthWithoutEffects(int _index, int _health)
    {
        Trees _tree = GetAt(_index);
        if (_tree == null)
        {
            return;
        }

        if (_health > 0)
        {
            _tree.SetHealthWithoutEffects(_health);
            return;
        }

        // 스냅샷이므로 쓰러짐 연출과 OnTreeFelled/OnCleared 없이 바로 치운다.
        _spawnedTrees.Remove(_tree);
        ReleaseTree(_tree);
    }

    // 번호표를 비우고 풀에 돌려준다. 쓰러짐 처리와 조용한 제거가 함께 쓴다.
    private void ReleaseTree(Trees _tree)
    {
        if (_indexLookup.Remove(_tree, out int _index))
        {
            _byIndex[_index] = null;
        }

        _pool.Release(_tree);
    }

    private void Clear()
    {
        foreach (Trees _tree in _spawnedTrees)
        {
            if (_tree != null)
            {
                _pool.Release(_tree);
            }
        }

        _spawnedTrees.Clear();
        _byIndex.Clear();
        _indexLookup.Clear();
    }

    private void HandleTreeFelled(Trees _tree)
    {
        _spawnedTrees.Remove(_tree);

        // 구독자가 IndexOf로 쓰러진 나무의 번호를 알 수 있도록 번호표는 알린 뒤에 비운다.
        _onTreeFelled.OnNext(_tree);
        ReleaseTree(_tree);

        // 쓰러짐 구독자(보상 등)가 모두 처리된 뒤에 알려야 마지막 나무 보상이 빠지지 않는다.
        if (_spawnedTrees.Count == 0)
        {
            _onCleared.OnNext(Unit.Default);
        }
    }
}
