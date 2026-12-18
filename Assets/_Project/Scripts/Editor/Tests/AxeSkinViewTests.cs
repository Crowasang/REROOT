using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 몸 소켓의 단계 도끼도 몸처럼 그림자만 남겨야 한다(주인 화면에 몸 도끼가 보이면 안 됨).
public class AxeSkinViewTests
{
    private GameObject _socket;
    private GameObject _model;

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_socket);
        Object.DestroyImmediate(_model);
    }

    [Test]
    public void SetShadowMode_AllTierModels_IncludingHidden()
    {
        _socket = new GameObject("AxeSocket");
        GameObject _rustic = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _rustic.transform.SetParent(_socket.transform, false);
        _model = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        AxeSkinView _view = _socket.AddComponent<AxeSkinView>();
        _view.Construct(new FakeTier(), CreateSettings(_rustic, _model));

        _view.SetShadowMode(ShadowCastingMode.ShadowsOnly);

        Renderer[] _renderers = _socket.GetComponentsInChildren<Renderer>(true);
        Assert.AreEqual(2, _renderers.Length);
        foreach (Renderer _renderer in _renderers)
        {
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, _renderer.shadowCastingMode, _renderer.name);
        }
    }

    private static AxeSkinSettings CreateSettings(GameObject _first, GameObject _second)
    {
        var _settings = ScriptableObject.CreateInstance<AxeSkinSettings>();
        var _serialized = new SerializedObject(_settings);
        SerializedProperty _skins = _serialized.FindProperty("_skins");
        _skins.arraySize = 2;
        _skins.GetArrayElementAtIndex(0).FindPropertyRelative("_model").objectReferenceValue = _first;
        _skins.GetArrayElementAtIndex(0).FindPropertyRelative("_scale").floatValue = 1f;
        _skins.GetArrayElementAtIndex(1).FindPropertyRelative("_model").objectReferenceValue = _second;
        _skins.GetArrayElementAtIndex(1).FindPropertyRelative("_scale").floatValue = 1f;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _settings;
    }

    private class FakeTier : IAxeTier
    {
        private readonly ReactiveProperty<int> _index = new ReactiveProperty<int>(0);
        public ReadOnlyReactiveProperty<int> Index => _index;
    }
}
