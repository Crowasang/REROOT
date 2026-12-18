using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer.Unity;
using Object = UnityEngine.Object;

// 유물 나무 위 빛기둥(모든 화면). 숲이 깔리면 유물 수만큼 빛기둥을 한 번 만들어(다음 숲에서는 다시 씀) 서 있는 유물 자리에 세우고,
// 유물이 쓰러지면 그 빛기둥만 끈다. 빛기둥은 안개를 받지 않아 멀리서도 길잡이가 된다.
public sealed class RelicBeamPresenter : IStartable, IDisposable
{
    private readonly IForest _forest;
    private readonly RelicSettings _settings;
    private readonly GameObject _beamPrefab;
    private readonly List<GameObject> _beams = new();
    private readonly Dictionary<int, GameObject> _bySlot = new();
    private readonly CompositeDisposable _disposables = new();
    private Transform _root;

    public RelicBeamPresenter(IForest _forest, RelicSettings _settings, GameObject _beamPrefab)
    {
        this._forest = _forest;
        this._settings = _settings;
        this._beamPrefab = _beamPrefab;
    }

    public void Start()
    {
        if (_beamPrefab == null)
        {
            return;
        }

        _forest.OnSpawned.Subscribe(_ => PlaceBeams()).AddTo(_disposables);
        _forest.OnTreeFelled.Where(_hit => _forest.IsRelic(_hit.Index)).Subscribe(_hit => HideBeam(_hit.Index)).AddTo(_disposables);
        if (_forest.Stage != null)
        {
            PlaceBeams();
        }
    }

    private void PlaceBeams()
    {
        _bySlot.Clear();
        IReadOnlyList<int> _slots = _forest.RelicSlots;
        EnsureBeams(_slots.Count);
        HashSet<int> _standing = new(RelicBeamPlan.StandingRelics(_forest));
        float _height = Mathf.Max(1f, _settings != null ? _settings.BeamHeight : 60f);
        for (int i = 0; i < _beams.Count; i++)
        {
            GameObject _beam = _beams[i];
            if (i >= _slots.Count || !_standing.Contains(_slots[i]))
            {
                _beam.SetActive(false);
                continue;
            }

            // 원기둥 메시는 높이 2(Y -1~1)라 반 높이만큼 올려 땅에서 시작하게 한다.
            Vector3 _position = _forest.PlacementOf(_slots[i]).Position;
            Transform _transform = _beam.transform;
            _transform.position = _position + Vector3.up * (_height * 0.5f);
            Vector3 _scale = _transform.localScale;
            _transform.localScale = new Vector3(_scale.x, _height * 0.5f, _scale.z);
            _beam.SetActive(true);
            _bySlot[_slots[i]] = _beam;
        }
    }

    private void EnsureBeams(int _count)
    {
        if (_root == null)
        {
            _root = new GameObject("RelicBeams").transform;
        }

        while (_beams.Count < _count)
        {
            GameObject _beam = Object.Instantiate(_beamPrefab, _root);
            _beam.SetActive(false);
            _beams.Add(_beam);
        }
    }

    private void HideBeam(int _slot)
    {
        if (_bySlot.TryGetValue(_slot, out GameObject _beam))
        {
            _beam.SetActive(false);
            _bySlot.Remove(_slot);
        }
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_root != null)
        {
            Object.Destroy(_root.gameObject);
        }
    }
}
