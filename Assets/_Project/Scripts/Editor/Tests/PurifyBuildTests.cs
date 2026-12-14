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
}
