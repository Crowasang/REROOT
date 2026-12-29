using System.Collections.Generic;

// 강화 카탈로그와 트리 화면의 노드가 맞는지, 선행 관계가 꼬이지 않았는지 검사한다.
// 노드 위치는 프리팹에, 관계는 데이터에 있어서 둘이 어긋나기 쉬우므로 여기서 잡는다.
public static class UpgradeTreeValidator
{
    private enum VisitState
    {
        Visiting,
        Done,
    }

    /// <summary>문제마다 한 줄씩 돌려준다. 비어 있으면 문제 없음.</summary>
    public static IReadOnlyList<string> Validate(UpgradeCatalog _catalog, IReadOnlyList<UpgradeData> _nodes)
    {
        List<string> _warnings = new();
        if (_catalog == null)
        {
            _warnings.Add("카탈로그가 비어 있음");
            return _warnings;
        }

        HashSet<UpgradeData> _inCatalog = new();
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade != null)
            {
                _inCatalog.Add(_upgrade);
            }
        }

        foreach (UpgradeData _upgrade in _inCatalog)
        {
            if (_upgrade.Currency == UpgradeCurrency.Wood && _upgrade.Category == UpgradeCategory.None)
            {
                _warnings.Add($"{Label(_upgrade)}: 분류 없음(Tab 강화창 탭에 안 보임)");
            }
        }

        HashSet<UpgradeData> _placed = new();
        foreach (UpgradeData _node in _nodes)
        {
            if (_node == null)
            {
                _warnings.Add("데이터가 연결되지 않은 노드가 있음");
                continue;
            }

            if (!_placed.Add(_node))
            {
                _warnings.Add($"{Label(_node)}: 노드 중복");
            }

            if (!_inCatalog.Contains(_node))
            {
                _warnings.Add($"{Label(_node)}: 노드는 있는데 카탈로그에 없음");
            }
        }

        foreach (UpgradeData _upgrade in _inCatalog)
        {
            if (!_placed.Contains(_upgrade))
            {
                _warnings.Add($"{Label(_upgrade)}: 카탈로그에 있는데 노드 없음");
            }
        }

        UpgradeData _ending = _catalog.EndingUpgrade;
        if (_ending != null)
        {
            if (!_inCatalog.Contains(_ending))
            {
                _warnings.Add($"{Label(_ending)}: 엔딩이 목록에 없음(저장되지 않음)");
            }

            if (_ending.MaxLevel != 1)
            {
                _warnings.Add($"{Label(_ending)}: 엔딩 최대 레벨이 1이 아님");
            }
        }

        // 다 사야 열리는 강화(RequiresMaxedPrerequisites, 지금은 쓰는 강화 없음)는 같은 재화 강화를 모두 선행으로 가져야 한다. 하나라도 빠지면 그걸 안 사고 엔딩으로 간다.
        foreach (UpgradeData _last in _inCatalog)
        {
            if (!_last.RequiresMaxedPrerequisites)
            {
                continue;
            }

            HashSet<UpgradeData> _listed = new(_last.Prerequisites);
            foreach (UpgradeData _upgrade in _inCatalog)
            {
                if (_upgrade != _last && _upgrade.Currency == _last.Currency && !_listed.Contains(_upgrade))
                {
                    _warnings.Add($"{Label(_upgrade)}: {Label(_last)}의 선행에 없음(다 사야 열리는 강화)");
                }
            }
        }

        Dictionary<UpgradeData, VisitState> _visits = new();
        HashSet<UpgradeData> _all = new(_inCatalog);
        _all.UnionWith(_placed);
        foreach (UpgradeData _upgrade in _all)
        {
            FindCycle(_upgrade, _visits, _warnings);
        }

        return _warnings;
    }

    // 선행 관계를 따라 내려가다가 지금 경로에 있는 강화를 다시 만나면 순환이다.
    private static void FindCycle(UpgradeData _upgrade, Dictionary<UpgradeData, VisitState> _visits, List<string> _warnings)
    {
        if (_visits.TryGetValue(_upgrade, out VisitState _state))
        {
            if (_state == VisitState.Visiting)
            {
                _warnings.Add($"{Label(_upgrade)}: 선행 관계 순환");
            }

            return;
        }

        _visits[_upgrade] = VisitState.Visiting;
        foreach (UpgradeData _prerequisite in _upgrade.Prerequisites)
        {
            if (_prerequisite != null)
            {
                FindCycle(_prerequisite, _visits, _warnings);
            }
        }

        _visits[_upgrade] = VisitState.Done;
    }

    private static string Label(UpgradeData _upgrade)
    {
        return string.IsNullOrEmpty(_upgrade.Id) ? _upgrade.name : _upgrade.Id;
    }
}
