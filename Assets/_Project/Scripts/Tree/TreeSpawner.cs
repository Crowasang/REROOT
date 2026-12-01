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

    [Header("풀")]
    [SerializeField] private int _poolDefaultCapacity = 1100;
    [SerializeField] private int _poolMaxSize = 1500;

    private readonly List<Trees> _spawnedTrees = new();
    private readonly List<Pose> _poses = new();
    private readonly Subject<Trees> _onTreeHit = new();
    private readonly Subject<Trees> _onTreeFelled = new();
    private readonly Subject<Unit> _onCleared = new();
    private TreePool _pool;

    public int RemainingCount => _spawnedTrees.Count;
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
        Clear();

        Vector3? _clearCenter = _keepClearPoint != null ? _keepClearPoint.position : null;
        ForestLayout.FillGrid(_poses, _spawnArea.bounds, _spacing, _positionJitter, _randomYaw, _clearCenter, _keepClearRadius);

        // 가운데는 첫 번째 나무, 바깥 테두리 구역은 두 번째 나무. 경계 굴곡이 세션마다 달라지도록 seed를 새로 뽑는다.
        Bounds _area = _spawnArea.bounds;
        int _seed = Random.Range(0, int.MaxValue);
        foreach (Pose _pose in _poses)
        {
            bool _isSecondary = StageTreePicker.IsSecondary(_pose.position, _area, _stage.SecondaryRatio, _stage.BorderWobble, _seed);
            TreeData _data = _isSecondary ? _stage.SecondaryTree : _stage.PrimaryTree;
            Trees _tree = _pool.Get(_data.Prefab);
            _tree.transform.SetPositionAndRotation(_pose.position, _pose.rotation);
            _spawnedTrees.Add(_tree);
        }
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
    }

    private void HandleTreeFelled(Trees _tree)
    {
        _spawnedTrees.Remove(_tree);
        _onTreeFelled.OnNext(_tree);
        _pool.Release(_tree);

        // 쓰러짐 구독자(보상 등)가 모두 처리된 뒤에 알려야 마지막 나무 보상이 빠지지 않는다.
        if (_spawnedTrees.Count == 0)
        {
            _onCleared.OnNext(Unit.Default);
        }
    }
}
