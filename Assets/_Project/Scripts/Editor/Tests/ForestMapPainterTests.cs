using NUnit.Framework;
using R3;
using UnityEngine;

// 숲 지도 그림: 칸 하나 = 픽셀 하나. 없는 칸은 투명, 서 있으면 거리에 따라 초록→보라, 쓰러지면 흙색. 쓰러진 유물은 따로 모은다.
public class ForestMapPainterTests
{
    private FakeForest _forest;
    private ForestMapSettings _settings;
    private ForestMapPainter _painter;

    [SetUp]
    public void SetUp()
    {
        // 한 변 7칸, 간격 2m, 가운데 반지름 3m는 비움
        _forest = new FakeForest { GridValue = new ForestGrid(40, 2f, 4, 3f, Vector2.zero) };
        _settings = ScriptableObject.CreateInstance<ForestMapSettings>();
        _painter = new ForestMapPainter(_forest, _settings);
    }

    [TearDown]
    public void TearDown()
    {
        _painter.Dispose();
        Object.DestroyImmediate(_settings);
    }

    private int StandingSlot()
    {
        for (int i = 0; i < _forest.Grid.SlotCount; i++)
        {
            if (_forest.Grid.Exists(i))
            {
                return i;
            }
        }

        return -1;
    }

    private Color32 PixelOf(int _slot)
    {
        Vector2Int _pixel = ForestMapCoords.PixelOf(_forest.Grid.CellCenter(_slot), _forest.Grid.Area, _forest.Grid.Spacing);
        return _painter.Texture.GetPixel(_pixel.x, _pixel.y);
    }

    [Test]
    public void Texture_IsSquarePointNoMips()
    {
        int _size = ForestMapCoords.SizeOf(_forest.Grid.Area, _forest.Grid.Spacing);

        Assert.AreEqual((_size, _size), (_painter.Texture.width, _painter.Texture.height));
        Assert.AreEqual(FilterMode.Point, _painter.Texture.filterMode);
        Assert.AreEqual(1, _painter.Texture.mipmapCount);
    }

    [Test]
    public void Spawned_ClearedCenter_IsTransparent()
    {
        _forest.Spawned.OnNext(Unit.Default);
        _painter.Upload();

        int _size = _painter.Texture.width;
        Assert.AreEqual(0f, _painter.Texture.GetPixel(_size / 2, _size / 2).a);
    }

    [Test]
    public void Spawned_StandingTree_IsOpaqueNotFelledColor()
    {
        int _slot = StandingSlot();
        _forest.Spawned.OnNext(Unit.Default);
        _painter.Upload();

        Color32 _pixel = PixelOf(_slot);
        Assert.AreEqual(255, _pixel.a);
        Assert.AreNotEqual((Color32)_settings.FelledColor, _pixel);
    }

    [Test]
    public void Felled_PaintsFelledColor()
    {
        int _slot = StandingSlot();
        _forest.Spawned.OnNext(Unit.Default);
        _forest.FelledSet.Add(_slot);
        _forest.Felled.OnNext(new ForestHit(_slot, Vector3.zero, 1, false, true));
        _painter.Upload();

        Assert.AreEqual((Color32)_settings.FelledColor, PixelOf(_slot));
    }

    [Test]
    public void Spawned_AlreadyFelled_PaintsFelledColor()
    {
        int _slot = StandingSlot();
        _forest.FelledSet.Add(_slot);
        _forest.Spawned.OnNext(Unit.Default);
        _painter.Upload();

        Assert.AreEqual((Color32)_settings.FelledColor, PixelOf(_slot));
    }

    [Test]
    public void ClearedRadius_CoversMostFelledTrees()
    {
        _forest.Spawned.OnNext(Unit.Default);
        Assert.AreEqual(0f, _painter.ClearedRadius(1f));

        int _slot = StandingSlot();
        _forest.FelledSet.Add(_slot);
        _forest.Felled.OnNext(new ForestHit(_slot, Vector3.zero, 1, false, true));

        float _distance = _forest.Grid.CellCenter(_slot).magnitude;
        Assert.AreEqual(_distance, _painter.ClearedRadius(1f), _forest.Grid.Spacing);
    }

    [Test]
    public void ClearedRadius_CountsRestoredForest()
    {
        _forest.FelledSet.Add(StandingSlot());
        _forest.Spawned.OnNext(Unit.Default);
        _forest.Spawned.OnNext(Unit.Default);

        Assert.Greater(_painter.ClearedRadius(1f), 0f);
    }

    [Test]
    public void StandingTrees_AreNotOneFlatColor()
    {
        _forest.Spawned.OnNext(Unit.Default);
        _painter.Upload();

        // 확대했을 때 나무가 한 그루씩 보이게, 이웃 나무끼리 밝기가 조금씩 다르다.
        var _greens = new System.Collections.Generic.HashSet<byte>();
        for (int i = 0; i < _forest.Grid.SlotCount; i++)
        {
            if (_forest.Grid.Exists(i))
            {
                _greens.Add(PixelOf(i).g);
            }
        }

        Assert.Greater(_greens.Count, 8);
    }

    [Test]
    public void FelledRelic_AddedToFoundRelics()
    {
        int _slot = StandingSlot();
        _forest.RelicList.Add(_slot);
        _forest.Spawned.OnNext(Unit.Default);
        Assert.AreEqual(0, _painter.FoundRelics.Count);

        _forest.FelledSet.Add(_slot);
        _forest.Felled.OnNext(new ForestHit(_slot, Vector3.zero, 1, false, true));

        CollectionAssert.AreEqual(new[] { _slot }, _painter.FoundRelics);
    }

    [Test]
    public void Spawned_AlreadyFelledRelic_CountedOnce()
    {
        int _slot = StandingSlot();
        _forest.RelicList.Add(_slot);
        _forest.FelledSet.Add(_slot);
        _forest.Spawned.OnNext(Unit.Default);
        _forest.Spawned.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { _slot }, _painter.FoundRelics);
    }
}
