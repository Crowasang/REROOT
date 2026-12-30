using System.Collections.Generic;

// 협동 팀 강화 레벨을 카탈로그 순서의 숫자 목록으로 바꾸는 계산(순수 계산).
// 네트워크로는 강화 이름 대신 카탈로그 번호와 레벨만 보낸다. TeamUpgradeSync가 쓴다.
public static class TeamUpgradeLevels
{
    /// <summary>카탈로그 순서대로 지금 레벨을 모은다. 빈 칸은 0.</summary>
    public static int[] Capture(UpgradeCatalog _catalog, IUpgradeService _upgrades)
    {
        IReadOnlyList<UpgradeData> _list = _catalog.Upgrades;
        int[] _levels = new int[_list.Count];
        for (int _i = 0; _i < _list.Count; _i++)
        {
            _levels[_i] = _upgrades.GetLevel(_list[_i]);
        }

        return _levels;
    }

    /// <summary>레벨 목록을 세이브 데이터 모양으로 바꾼다. UpgradeService.Load에 넘기면 그 레벨로 맞춰진다.
    /// 카탈로그보다 긴 목록과 0레벨은 넣지 않는다.</summary>
    public static SaveData ToSaveData(UpgradeCatalog _catalog, IReadOnlyList<int> _levels)
    {
        SaveData _data = new();
        IReadOnlyList<UpgradeData> _list = _catalog.Upgrades;
        int _count = System.Math.Min(_list.Count, _levels.Count);
        for (int _i = 0; _i < _count; _i++)
        {
            if (_list[_i] != null && _levels[_i] > 0)
            {
                _data.UpgradeLevels[_list[_i].Id] = _levels[_i];
            }
        }

        return _data;
    }

    /// <summary>카탈로그 번호. 없으면 -1.</summary>
    public static int IndexOf(UpgradeCatalog _catalog, UpgradeData _upgrade)
    {
        if (_upgrade == null)
        {
            return -1;
        }

        IReadOnlyList<UpgradeData> _list = _catalog.Upgrades;
        for (int _i = 0; _i < _list.Count; _i++)
        {
            if (_list[_i] == _upgrade)
            {
                return _i;
            }
        }

        return -1;
    }

    /// <summary>번호의 강화. 범위 밖이면 null(조작된 요청도 여기서 걸러진다).</summary>
    public static UpgradeData At(UpgradeCatalog _catalog, int _index)
    {
        IReadOnlyList<UpgradeData> _list = _catalog.Upgrades;
        return _index >= 0 && _index < _list.Count ? _list[_index] : null;
    }

    /// <summary>요청한 사람이 본 레벨에서 한 칸 산다(서버). 그사이 레벨이 바뀌었으면 사지 않는다: 본 값보다 비싼 다음 칸을 모르고 사지 않게.</summary>
    public static bool TryPurchaseSeen(IUpgradeService _upgrades, UpgradeData _upgrade, int _seenLevel)
        => _upgrade != null && _upgrades.GetLevel(_upgrade) == _seenLevel && _upgrades.TryPurchase(_upgrade);
}
