using System.Collections.Generic;
using UnityEngine;

// 강화 노드 자리 계산(순수 계산). 협동 강화창(CoopUpgradePanel)을 만드는 에디터 도구가 쓴다.
// 선행이 없는 강화(시작 노드)마다 갈래 하나를 맨 아래 줄(0)에 옆으로 나란히 세우고,
// 다음 강화는 선행 강화보다 한 줄 위에 놓는다. 같은 갈래·같은 줄에 여럿이면 옆 칸으로 펼치고, 다음 갈래는 그만큼 오른쪽으로 밀린다.
// 결과는 (열, 줄). 줄은 위로 갈수록 커진다.
public static class UpgradeTreeLayout
{
    public static Dictionary<UpgradeData, Vector2Int> Compute(IReadOnlyList<UpgradeData> _upgrades)
    {
        HashSet<UpgradeData> _inList = new();
        foreach (UpgradeData _upgrade in _upgrades)
        {
            if (_upgrade != null)
            {
                _inList.Add(_upgrade);
            }
        }

        Dictionary<UpgradeData, int> _rows = new();
        Dictionary<UpgradeData, UpgradeData> _roots = new();
        foreach (UpgradeData _upgrade in _inList)
        {
            Resolve(_upgrade, _inList, _rows, _roots, new HashSet<UpgradeData>());
        }

        // 갈래 순서는 시작 노드가 목록에 나온 순서. 갈래 안에서는 줄마다 목록 순서대로 옆 칸을 채운다.
        List<UpgradeData> _branchOrder = new();
        Dictionary<UpgradeData, List<UpgradeData>> _branchMembers = new();
        HashSet<UpgradeData> _placed = new();
        foreach (UpgradeData _upgrade in _upgrades)
        {
            // 빈 칸과 목록에 두 번 들어간 강화는 한 번만 놓는다.
            if (_upgrade == null || !_placed.Add(_upgrade))
            {
                continue;
            }

            UpgradeData _root = _roots[_upgrade];
            if (!_branchMembers.TryGetValue(_root, out List<UpgradeData> _members))
            {
                _members = new List<UpgradeData>();
                _branchMembers.Add(_root, _members);
                _branchOrder.Add(_root);
            }

            _members.Add(_upgrade);
        }

        Dictionary<UpgradeData, Vector2Int> _cells = new();
        int _branchStart = 0;
        foreach (UpgradeData _root in _branchOrder)
        {
            Dictionary<int, int> _usedPerRow = new();
            int _width = 1;
            foreach (UpgradeData _member in _branchMembers[_root])
            {
                int _row = _rows[_member];
                _usedPerRow.TryGetValue(_row, out int _used);
                _cells[_member] = new Vector2Int(_branchStart + _used, _row);
                _usedPerRow[_row] = _used + 1;
                _width = Mathf.Max(_width, _used + 1);
            }

            _branchStart += _width;
        }

        return _cells;
    }

    // 줄 = 목록 안 선행 강화 중 가장 높은 줄 + 1. 갈래 = 첫 번째 선행 강화의 갈래. 순환은 시작 노드로 끊는다.
    private static void Resolve(UpgradeData _upgrade, HashSet<UpgradeData> _inList, Dictionary<UpgradeData, int> _rows,
        Dictionary<UpgradeData, UpgradeData> _roots, HashSet<UpgradeData> _visiting)
    {
        if (_rows.ContainsKey(_upgrade))
        {
            return;
        }

        _visiting.Add(_upgrade);
        int _row = 0;
        UpgradeData _root = _upgrade;
        bool _hasRoot = false;
        foreach (UpgradeData _prerequisite in _upgrade.Prerequisites)
        {
            if (_prerequisite == null || !_inList.Contains(_prerequisite) || _visiting.Contains(_prerequisite))
            {
                continue;
            }

            Resolve(_prerequisite, _inList, _rows, _roots, _visiting);
            _row = Mathf.Max(_row, _rows[_prerequisite] + 1);
            if (!_hasRoot)
            {
                _root = _roots[_prerequisite];
                _hasRoot = true;
            }
        }

        _visiting.Remove(_upgrade);
        _rows[_upgrade] = _row;
        _roots[_upgrade] = _root;
    }
}
