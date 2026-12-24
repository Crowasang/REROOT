using NUnit.Framework;
using UnityEngine;

// 안개 너머라 안 보이는 캐릭터(일꾼·다른 플레이어)를 그리지 않게 하는 레이어 설정
public class CharacterCullingTests
{
    private GameObject _object;

    [SetUp]
    public void SetUp()
    {
        _object = new GameObject("Root");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_object);
    }

    [Test]
    public void Limit_캐릭터_레이어만_안개_끝에서_자른다()
    {
        Camera _camera = _object.AddComponent<Camera>();

        CharacterCulling.Limit(_camera, 150f);

        float[] _distances = _camera.layerCullDistances;
        for (int i = 0; i < _distances.Length; i++)
        {
            Assert.AreEqual(i == CharacterCulling.LAYER ? 150f : 0f, _distances[i], $"{i}");
        }
    }

    [Test]
    public void Assign_꺼진_자식까지_레이어를_바꾼다()
    {
        GameObject _child = new("Axe");
        _child.transform.SetParent(_object.transform);
        _child.SetActive(false);

        CharacterCulling.Assign(_object.transform);

        Assert.AreEqual(CharacterCulling.LAYER, _object.layer);
        Assert.AreEqual(CharacterCulling.LAYER, _child.layer);
    }
}
