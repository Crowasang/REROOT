using System;
using R3;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;

// 도끼가 붙는 자리(손 AxeSocket, 날아가는 도끼)에 단다. 처음 한 번 단계별 도끼 모델을 모두 자기 아래에 만들어 두고,
// 지금 단계(IAxeTier) 하나만 켠다. 자기 아래에 이미 있는 도끼(녹슨 도끼)는 0번으로 그대로 쓰고,
// 다른 단계는 그 녹슨 도끼 자리에서 AxeSkin 차이만큼 옮겨 놓는다(소켓마다 녹슨 도끼 자리가 달라도 맞는다).
public class AxeSkinView : MonoBehaviour
{
    private IAxeTier _tier;
    private GameObject[] _models = Array.Empty<GameObject>();
    private IDisposable _subscription;
    private bool _isHeld = true;

    [Inject]
    public void Construct(IAxeTier _tier, AxeSkinSettings _settings)
    {
        this._tier = _tier;
        Build(_settings);
        if (isActiveAndEnabled)
        {
            Subscribe();
        }
    }

    /// <summary>도끼를 보이거나 숨긴다(엔딩에서 심는 사람은 도끼를 내려놓는다).</summary>
    public void SetHeld(bool _isHeld)
    {
        this._isHeld = _isHeld;
        Apply(_tier != null ? _tier.Index.CurrentValue : 0);
    }

    /// <summary>모든 단계 모델(꺼진 것 포함)의 그림자 방식을 바꾼다. 주인은 자기 몸 도끼를 그림자로만 둔다.</summary>
    public void SetShadowMode(ShadowCastingMode _mode)
    {
        foreach (Renderer _renderer in GetComponentsInChildren<Renderer>(true))
        {
            _renderer.shadowCastingMode = _mode;
        }
    }

    // 풀에서 다시 켜질 때도 지금 단계를 바로 입힌다.
    private void OnEnable()
    {
        if (_tier != null)
        {
            Subscribe();
        }
    }

    private void OnDisable()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void Subscribe()
    {
        _subscription?.Dispose();
        _subscription = _tier.Index.Subscribe(Apply);
    }

    private void Apply(int _index)
    {
        for (int i = 0; i < _models.Length; i++)
        {
            if (_models[i] != null)
            {
                _models[i].SetActive(_isHeld && i == _index);
            }
        }
    }

    private void Build(AxeSkinSettings _settings)
    {
        _models = new GameObject[_settings.Skins.Count];
        Transform _base = transform.childCount > 0 ? transform.GetChild(0) : null;
        if (_models.Length > 0 && _base != null)
        {
            _models[0] = _base.gameObject;
        }

        Renderer _baseRenderer = _base != null ? _base.GetComponentInChildren<Renderer>(true) : null;
        for (int i = 0; i < _models.Length; i++)
        {
            AxeSkin _skin = _settings.Skins[i];
            if (_models[i] != null || _skin.Model == null)
            {
                continue;
            }

            GameObject _model = Instantiate(_skin.Model, transform);
            _model.name = _skin.Model.name;
            Place(_model.transform, _base, _skin);
            foreach (Transform _child in _model.GetComponentsInChildren<Transform>(true))
            {
                // 1인칭 팔처럼 전용 레이어로 그리는 소켓이면 새 모델도 같은 레이어로 그린다.
                _child.gameObject.layer = gameObject.layer;
            }

            foreach (Collider _collider in _model.GetComponentsInChildren<Collider>(true))
            {
                _collider.enabled = false;
            }

            if (_baseRenderer != null)
            {
                foreach (Renderer _renderer in _model.GetComponentsInChildren<Renderer>(true))
                {
                    _renderer.shadowCastingMode = _baseRenderer.shadowCastingMode;
                }
            }

            _models[i] = _model;
        }
    }

    // 녹슨 도끼 자리(base, 없으면 원점) 안에서 AxeSkin 차이만큼 옮긴 자리.
    private static void Place(Transform _model, Transform _base, AxeSkin _skin)
    {
        Vector3 _position = _base != null ? _base.localPosition : Vector3.zero;
        Quaternion _rotation = _base != null ? _base.localRotation : Quaternion.identity;
        Vector3 _scale = _base != null ? _base.localScale : Vector3.one;
        _model.SetLocalPositionAndRotation(
            _position + _rotation * Vector3.Scale(_scale, _skin.LocalPosition),
            _rotation * Quaternion.Euler(_skin.LocalEuler));
        _model.localScale = _scale * _skin.Scale;
    }
}
