using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 숲 지도 창(M)과 숲을 잇는다. Tab 강화창처럼 어디서든 열고 닫으며 게임은 멈추지 않는다(멀티).
// Tab 강화창과는 하나만 켜진다: Tab을 누르면 지도는 커서를 건드리지 않고 조용히 닫히고(강화창이 이어 쓴다), 강화창이 열려 있을 때 M을 누르면 강화창이 닫히고 지도가 열린다.
// ESC 메뉴가 열려 있으면 열지 않는다.
// 열면 벤 자리 둘레만 크게 보여 주고(벨수록 넓어진다), 휠로 배율을 바꾼다. 배율은 열 때마다 자동으로 돌아온다.
// 열려 있는 동안만 RefreshSeconds마다 지도 그림을 올리고 표시를 옮긴다(후반엔 1초에 수만 그루가 쓰러진다).
public sealed class ForestMapPresenter : IStartable, IEffectWarmup, IDisposable
{
    private static readonly Vector3 GRINDER_POSITION = Vector3.zero;
    // 켜 둔 창이 한 번 그려질 때까지 기다리는 프레임 수
    private const int WARM_FRAMES = 3;

    private readonly IForestMapView _view;
    private readonly ICoopUpgradeView _upgradeView;
    private readonly ForestMapPainter _painter;
    private readonly IForest _forest;
    private readonly ICoopRun _run;
    private readonly CoopSettings _settings;
    private readonly ForestMapSettings _mapSettings;
    private readonly ILocalPlayer _localPlayer;
    private readonly ICoopCursor _cursor;
    private readonly NetworkManager _networkManager;
    private readonly WorldTreeView _worldTree;
    private readonly ILearnedControls _learned;
    private readonly CompositeDisposable _disposables = new();
    private readonly List<Vector2> _others = new();
    private readonly List<Vector2> _relics = new();
    private IDisposable _refreshLoop;
    private bool _isOpen;
    // 자동 크기에 곱하는 값(1 = 자동, 작을수록 확대)
    private float _zoom = 1f;

    public ForestMapPresenter(IForestMapView _view, ICoopUpgradeView _upgradeView, ForestMapPainter _painter, IForest _forest, ICoopRun _run, CoopSettings _settings,
        ForestMapSettings _mapSettings, ILocalPlayer _localPlayer, ICoopCursor _cursor, NetworkManager _networkManager, WorldTreeView _worldTree, ILearnedControls _learned)
    {
        this._view = _view;
        this._upgradeView = _upgradeView;
        this._painter = _painter;
        this._forest = _forest;
        this._run = _run;
        this._settings = _settings;
        this._mapSettings = _mapSettings;
        this._localPlayer = _localPlayer;
        this._cursor = _cursor;
        this._networkManager = _networkManager;
        this._worldTree = _worldTree;
        this._learned = _learned;
    }

    public void Start()
    {
        _view.Hide();
        _view.OnToggleRequested.Subscribe(_ => Toggle()).AddTo(_disposables);
        _view.OnCancelRequested.Subscribe(_ => Close(true)).AddTo(_disposables);
        _view.OnZoomRequested.Subscribe(Zoom).AddTo(_disposables);
        _upgradeView.OnToggleRequested.Subscribe(_ => HideForOtherWindow()).AddTo(_disposables);
        // 엔딩 연출·크레딧·엔딩 창 동안은 닫고 열지 않는다.
        _cursor.AreWindowsBlocked.Where(_isBlocked => _isBlocked).Subscribe(_ => Close(true)).AddTo(_disposables);
        // 나가거나 연결이 끊겨 내 플레이어가 없어지면 닫는다.
        _localPlayer.Player.Where(_player => _player == null).Subscribe(_ => Close(false)).AddTo(_disposables);
        // 지도 위에서 Tab 창을 열고 닫으면 커서가 다시 잠긴다(창 상태는 하나). 그러면 지도도 닫는다(안 그러면 어두운 지도 밑에서 게임이 움직인다).
        _cursor.IsLocked.Where(_isLocked => _isLocked && _isOpen).Subscribe(_ => Close(false)).AddTo(_disposables);
    }

    /// <summary>로딩 화면 뒤에서 지도를 한 번 그린다(첫 그림 올리기·글자 준비). 커서와 열림 상태는 건드리지 않는다.</summary>
    public void Warm(Vector3 _point, Vector3 _forward)
    {
        if (_isOpen || _localPlayer.Player.CurrentValue == null)
        {
            return;
        }

        _view.SetMap(_painter.Texture);
        _view.Show();
        Refresh();
        Observable.TimerFrame(WARM_FRAMES).Where(_ => !_isOpen).Subscribe(_ => _view.Hide()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _refreshLoop?.Dispose();
        _disposables.Dispose();
    }

    private void Toggle()
    {
        if (_isOpen)
        {
            Close(true);
            return;
        }

        if (_localPlayer.Player.CurrentValue == null || _cursor.IsMenuOpen.CurrentValue || _cursor.AreWindowsBlocked.CurrentValue)
        {
            return;
        }

        _isOpen = true;
        // 직접 열어 봤으니 퀘스트 칸이 지도 키를 더 알려 주지 않는다.
        _learned.MarkMapOpened();
        _zoom = 1f;
        _view.SetMap(_painter.Texture);
        _view.Show();
        Refresh();
        // 열기를 마친 뒤 커서를 푼다(위의 잠김 감시가 여는 도중에 닫지 않게).
        _cursor.OpenWindow();
        _refreshLoop = Observable.Interval(TimeSpan.FromSeconds(_mapSettings.RefreshSeconds)).Subscribe(_ => Refresh());
    }

    private void Zoom(int _direction)
    {
        CoopPlayer _me = _localPlayer.Player.CurrentValue;
        if (!_isOpen || _me == null)
        {
            return;
        }

        float _auto = AutoSize(_me);
        float _size = _auto * _zoom * (_direction > 0 ? 1f / _mapSettings.ZoomStep : _mapSettings.ZoomStep);
        _zoom = Mathf.Clamp(_size, Mathf.Min(_auto, _mapSettings.MinViewRadius), _forest.Grid.Area.size.x) / _auto;
        Refresh();
    }

    // 벤 자리와 나, 가운데 분쇄기가 모두 들어오는 한 변 길이(m)
    private float AutoSize(CoopPlayer _me)
    {
        Vector3 _offset = _me.transform.position - _forest.Grid.Area.center;
        _offset.y = 0f;
        float _radius = Mathf.Max(_painter.ClearedRadius(_mapSettings.ClearedShare), _offset.magnitude);
        return ForestMapCoords.AutoViewSize(_radius, _mapSettings.MinViewRadius, _mapSettings.ViewMargin, _forest.Grid.Area.size.x);
    }

    private void Close(bool _relockCursor)
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        _refreshLoop?.Dispose();
        _refreshLoop = null;
        _view.Hide();
        _cursor.CloseWindow(_relockCursor);
    }

    // 다른 창(Tab 강화창)이 이어 열린다. 커서 창 상태는 그 창이 OpenWindow로 이어 쓰니 건드리지 않는다.
    private void HideForOtherWindow()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        _refreshLoop?.Dispose();
        _refreshLoop = null;
        _view.Hide();
    }

    private void Refresh()
    {
        CoopPlayer _me = _localPlayer.Player.CurrentValue;
        if (_me == null)
        {
            Close(false);
            return;
        }

        _painter.Upload();

        int _goal = Math.Max(1, _settings.TreeGoal);
        int _felled = Math.Min(_run.TreesFelled.CurrentValue, _goal);
        _view.SetStats(ForestProgress.FlooredPercent(_felled, _goal), _goal - _felled);

        Bounds _area = _forest.Grid.Area;
        float _auto = AutoSize(_me);
        Rect _visible = ForestMapCoords.ViewOf(_me.transform.position, _auto * _zoom, _auto, _area);
        _view.SetView(_visible);
        _others.Clear();
        foreach (NetworkObject _object in _networkManager.SpawnManager.SpawnedObjectsList)
        {
            if (_object.TryGetComponent(out CoopPlayer _player) && _player != _me)
            {
                _others.Add(MarkerOf(_player.transform.position, _area, _visible));
            }
        }

        _relics.Clear();
        foreach (int _relic in _painter.FoundRelics)
        {
            Vector2 _cell = _forest.Grid.CellCenter(_relic);
            Vector2 _position = ForestMapCoords.NormalizedOf(new Vector3(_cell.x, 0f, _cell.y), _area);
            // 이미 찾은 유물이라 안 보이는 것은 가장자리에 쌓지 않고 뺀다.
            if (_visible.Contains(_position))
            {
                _relics.Add(ForestMapCoords.ToView(_position, _visible));
            }
        }

        _view.SetMarkers(
            MarkerOf(GRINDER_POSITION, _area, _visible),
            MarkerOf(_worldTree.transform.position, _area, _visible),
            MarkerOf(_me.transform.position, _area, _visible),
            // 몸 루트(물리)는 돌지 않고 카메라·몸 모델만 돈다. 바라보는 쪽은 카메라로 읽는다.
            ForestMapCoords.YawToMap(_me.Camera.transform.eulerAngles.y),
            _others,
            _relics);
    }

    private static Vector2 MarkerOf(Vector3 _world, Bounds _area, Rect _visible)
    {
        return ForestMapCoords.ToView(ForestMapCoords.NormalizedOf(_world, _area), _visible);
    }
}
