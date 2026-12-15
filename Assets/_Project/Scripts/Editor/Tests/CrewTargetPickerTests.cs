using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 일꾼 나무 고르기: 예약 안 된 후보 중 수평 거리가 가장 가까운 것, 같으면 번호가 작은 것.
public class CrewTargetPickerTests
{
    private static Vector3 PositionOf(Dictionary<int, Vector3> _map, int _index) => _map[_index];

    [Test]
    public void Picks_Nearest()
    {
        var _map = new Dictionary<int, Vector3> { [10] = new(5, 0, 0), [11] = new(2, 0, 0), [12] = new(9, 0, 0) };
        Assert.IsTrue(CrewTargetPicker.TryPick(Vector3.zero, new List<int> { 10, 11, 12 }, i => PositionOf(_map, i), new HashSet<int>(), out int _index));
        Assert.AreEqual(11, _index);
    }

    [Test]
    public void Skips_Reserved()
    {
        var _map = new Dictionary<int, Vector3> { [10] = new(5, 0, 0), [11] = new(2, 0, 0) };
        Assert.IsTrue(CrewTargetPicker.TryPick(Vector3.zero, new List<int> { 10, 11 }, i => PositionOf(_map, i), new HashSet<int> { 11 }, out int _index));
        Assert.AreEqual(10, _index);
    }

    [Test]
    public void Tie_PicksSmallerIndex()
    {
        var _map = new Dictionary<int, Vector3> { [7] = new(3, 0, 0), [3] = new(0, 0, 3) };
        Assert.IsTrue(CrewTargetPicker.TryPick(Vector3.zero, new List<int> { 7, 3 }, i => PositionOf(_map, i), new HashSet<int>(), out int _index));
        Assert.AreEqual(3, _index);
    }

    [Test]
    public void IgnoresHeight()
    {
        // 높이만 다른 두 후보는 같은 거리로 보고 번호가 작은 쪽을 고른다.
        var _map = new Dictionary<int, Vector3> { [5] = new(2, 50, 0), [6] = new(2, 0, 0) };
        Assert.IsTrue(CrewTargetPicker.TryPick(Vector3.zero, new List<int> { 6, 5 }, i => PositionOf(_map, i), new HashSet<int>(), out int _index));
        Assert.AreEqual(5, _index);
    }

    [Test]
    public void Empty_OrAllReserved_ReturnsFalse()
    {
        var _map = new Dictionary<int, Vector3> { [1] = new(1, 0, 0) };
        Assert.IsFalse(CrewTargetPicker.TryPick(Vector3.zero, new List<int>(), i => PositionOf(_map, i), new HashSet<int>(), out _));
        Assert.IsFalse(CrewTargetPicker.TryPick(Vector3.zero, new List<int> { 1 }, i => PositionOf(_map, i), new HashSet<int> { 1 }, out _));
    }
}
