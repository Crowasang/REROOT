using NUnit.Framework;
using UnityEngine;

// 나무 배치: seed와 자리 번호만으로 모든 컴퓨터에서 같은 위치·방향·크기·종류가 나온다.
public class ForestPlacementTests
{
    private static readonly ForestGrid GRID = new(10_000, 2.5f, 20, 14f, Vector2.zero);

    private static TreePlacement PlaceAt(int _seed, int _slot)
    {
        return ForestPlacement.Place(GRID, _seed, _slot, 0.6f, 2.5f, 0.2f, 0.3f, 4f);
    }

    [Test]
    public void SameSeed_SamePlacement()
    {
        for (int _slot = 0; _slot < 2_000; _slot += 37)
        {
            TreePlacement _a = PlaceAt(123, _slot);
            TreePlacement _b = PlaceAt(123, _slot);
            Assert.AreEqual(_a.Position, _b.Position);
            Assert.AreEqual(_a.Yaw, _b.Yaw);
            Assert.AreEqual(_a.Scale, _b.Scale);
            Assert.AreEqual(_a.IsSecondary, _b.IsSecondary);
        }
    }

    [Test]
    public void DifferentSeed_DifferentPlacement()
    {
        int _different = 0;
        const int SAMPLES = 200;
        for (int _i = 0; _i < SAMPLES; _i++)
        {
            if (PlaceAt(1, _i).Position != PlaceAt(2, _i).Position)
            {
                _different++;
            }
        }

        Assert.Greater(_different, SAMPLES * 9 / 10);
    }

    [Test]
    public void Jitter_StaysInsideCell()
    {
        for (int _slot = 0; _slot < GRID.SlotCount; _slot += 13)
        {
            // 흔들림 값이 칸보다 커도 칸 밖으로 나가지 않는다.
            TreePlacement _placement = ForestPlacement.Place(GRID, 7, _slot, 5f, 2.5f, 0.2f, 0.3f, 4f);
            Vector2 _flat = new(_placement.Position.x, _placement.Position.z);
            Assert.LessOrEqual(Vector2.Distance(_flat, GRID.CellCenter(_slot)), GRID.Spacing * 0.5f + 0.0001f);
            Assert.AreEqual(0f, _placement.Position.y);
            Assert.That(_placement.Scale, Is.InRange(2.5f * 0.8f, 2.5f * 1.2f));
        }
    }

    [Test]
    public void Border_IsSecondary()
    {
        int _corner = -1;
        int _middle = -1;
        float _cornerDistance = 0f;
        float _middleDistance = float.MaxValue;
        for (int _slot = 0; _slot < GRID.SlotCount; _slot++)
        {
            if (!GRID.Exists(_slot))
            {
                continue;
            }

            float _distance = GRID.CellCenter(_slot).magnitude;
            if (_distance > _cornerDistance)
            {
                _cornerDistance = _distance;
                _corner = _slot;
            }

            if (_distance < _middleDistance)
            {
                _middleDistance = _distance;
                _middle = _slot;
            }
        }

        Assert.IsTrue(PlaceAt(5, _corner).IsSecondary);
        Assert.IsFalse(PlaceAt(5, _middle).IsSecondary);
    }
}
