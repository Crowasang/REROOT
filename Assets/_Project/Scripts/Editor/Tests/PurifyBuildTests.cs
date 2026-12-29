using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 빌드에서도 정화가 되는지: 셰이더를 이름 찾기가 아니라 에셋 참조로 들고, 숲 재질이 쓰는 키워드 조합마다
// 정화 셰이더 재질(빌드에 변형을 남기는 대리 재질)이 있어야 한다. 없으면 빌드에서 셰이더·변형이 빠진다.
public class PurifyBuildTests
{
    private const string SETTINGS = "Assets/_Project/Data/Coop/PurifySettings_01_Default.asset";

    [Test]
    public void DefaultSettings_ReferencesPurifyShader()
    {
        PurifySettings _settings = AssetDatabase.LoadAssetAtPath<PurifySettings>(SETTINGS);

        Assert.IsNotNull(_settings.Shader);
        Assert.AreEqual("REROOT/Purify", _settings.Shader.name);
    }

    [Test]
    public void DefaultSettings_CoversForestKeywordSets()
    {
        PurifySettings _settings = AssetDatabase.LoadAssetAtPath<PurifySettings>(SETTINGS);
        List<Material> _sources = PurifyVariantBuilder.ForestSourceMaterials();
        if (_sources.Count == 0)
        {
            Assert.Ignore("숲 재질(Art/Varco, 깃 밖)이 없는 컴퓨터");
        }

        HashSet<string> _covered = new(_settings.VariantMaterials
            .Where(_m => _m != null && _m.shader == _settings.Shader)
            .Select(PurifyVariantBuilder.KeywordKey));
        foreach (Material _source in _sources)
        {
            Assert.IsTrue(_covered.Contains(PurifyVariantBuilder.KeywordKey(_source)), $"{_source.name}의 키워드 조합 [{PurifyVariantBuilder.KeywordKey(_source)}]을 덮는 정화 대리 재질이 없다");
        }
    }

    // 세계수의 껍질·금(_WORLD_TREE)은 실행 중에만 켜져, 대리 재질이 없으면 빌드에서 통째로 빠진다.
    [Test]
    public void DefaultSettings_CoversWorldTreeBarkAndCracks()
    {
        PurifySettings _settings = AssetDatabase.LoadAssetAtPath<PurifySettings>(SETTINGS);
        if (PurifyVariantBuilder.ForestSourceMaterials().Count == 0)
        {
            Assert.Ignore("숲 재질(Art/Varco, 깃 밖)이 없는 컴퓨터");
        }

        IEnumerable<string> _covered = _settings.VariantMaterials.Where(_m => _m != null).Select(PurifyVariantBuilder.KeywordKey);

        CollectionAssert.Contains(_covered, PurifyVariantBuilder.WorldTreeKey());
    }

    // 세계수는 안개를 덜 받는다: 재질 값 _PurifyFogScale(기본 1 = 숲 나무는 그대로).
    [Test]
    public void PurifyShader_HasFogScaleDefaultOne()
    {
        Shader _shader = Shader.Find("REROOT/Purify");
        int _index = _shader.FindPropertyIndex("_PurifyFogScale");

        Assert.GreaterOrEqual(_index, 0);
        Assert.AreEqual(1f, _shader.GetPropertyDefaultFloatValue(_index), 1e-5f);
    }

    // 벤 나무가 쓰러지는 연출(TreePopRenderer)은 RenderMeshInstanced로 그린다. 대리 재질에 인스턴싱이 꺼져 있으면
    // 빌드가 정화 셰이더의 인스턴싱 변형을 빼서 빌드에서만 나무가 연출 없이 사라진다.
    [Test]
    public void DefaultSettings_VariantMaterialsKeepInstancing()
    {
        PurifySettings _settings = AssetDatabase.LoadAssetAtPath<PurifySettings>(SETTINGS);

        Assert.IsNotEmpty(_settings.VariantMaterials);
        foreach (Material _material in _settings.VariantMaterials)
        {
            Assert.IsTrue(_material.enableInstancing, $"{_material.name}에 GPU 인스턴싱이 꺼져 있다");
        }
    }

    [Test]
    public void PurpleMistMaterial_UsesMistShader()
    {
        Material _material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_01_PurpleMist.mat");

        Assert.IsNotNull(_material);
        Assert.AreEqual("REROOT/PurpleMist", _material.shader.name);
        Assert.IsTrue(_material.enableInstancing);
    }

    // 숲 남쪽 끝 모서리(약 3km)에서도 세계수가 잘리지 않게.
    [Test]
    public void PlayerCamera_FarEnoughForWorldTree()
    {
        GameObject _player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Coop/CoopPlayer.prefab");

        Assert.GreaterOrEqual(_player.GetComponentInChildren<Camera>(true).farClipPlane, 3200f);
    }
}
