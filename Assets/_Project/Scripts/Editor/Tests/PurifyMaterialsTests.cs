using NUnit.Framework;
using UnityEngine;

// 정화 재질 복제: 원본(Art/Varco, 깃 밖)은 그대로 두고 셰이더만 바꾼 복제본을 원본마다 하나씩 쓴다.
public class PurifyMaterialsTests
{
    private const string LIT = "Universal Render Pipeline/Lit";

    private PurifyMaterials _purify;
    private PurifySettings _settings;
    private Material _source;

    [SetUp]
    public void SetUp()
    {
        _settings = PurifyTestSettings.Create(Shader.Find("REROOT/Purify"));
        _purify = new PurifyMaterials(_settings);
        _source = new Material(Shader.Find(LIT));
        _source.SetColor("_BaseColor", new Color(0.2f, 0.6f, 0.3f));
    }

    [TearDown]
    public void TearDown()
    {
        _purify.Dispose();
        Object.DestroyImmediate(_source);
        Object.DestroyImmediate(_settings);
    }

    [Test]
    public void Get_UsesPurifyShader_KeepsColor()
    {
        Material _clone = _purify.Get(_source);

        Assert.AreEqual("REROOT/Purify", _clone.shader.name);
        Assert.Less(Vector4.Distance(new Color(0.2f, 0.6f, 0.3f), _clone.GetColor("_BaseColor")), 1e-4f);
        Assert.IsTrue(_clone.enableInstancing);
    }

    [Test]
    public void Get_SameSource_ReturnsSameClone() => Assert.AreSame(_purify.Get(_source), _purify.Get(_source));

    [Test]
    public void Get_DoesNotChangeSource()
    {
        _purify.Get(_source);

        Assert.AreEqual(LIT, _source.shader.name);
    }

    [Test]
    public void Get_Null_ReturnsNull() => Assert.IsNull(_purify.Get(null));

    [Test]
    public void Get_KeepsAlphaClipKeyword()
    {
        _source.EnableKeyword("_ALPHATEST_ON");

        Assert.IsTrue(_purify.Get(_source).IsKeywordEnabled("_ALPHATEST_ON"));
    }

    [Test]
    public void Get_NoShaderInSettings_ReturnsSource()
    {
        PurifySettings _empty = PurifyTestSettings.Create(null);
        PurifyMaterials _none = new(_empty);
        try
        {
            Assert.AreSame(_source, _none.Get(_source));
        }
        finally
        {
            _none.Dispose();
            Object.DestroyImmediate(_empty);
        }
    }

    [Test]
    public void Get_NotLit_ReturnsSource()
    {
        Material _unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        try
        {
            Assert.AreSame(_unlit, _purify.Get(_unlit));
        }
        finally
        {
            Object.DestroyImmediate(_unlit);
        }
    }

    [Test]
    public void Apply_SwapsRendererMaterials()
    {
        GameObject _root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            Renderer _renderer = _root.GetComponent<Renderer>();
            _renderer.sharedMaterial = _source;

            _purify.Apply(_root);

            Assert.AreSame(_purify.Get(_source), _renderer.sharedMaterial);
        }
        finally
        {
            Object.DestroyImmediate(_root);
        }
    }
}
