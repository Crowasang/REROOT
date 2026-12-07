using System;
using System.Collections.Generic;

// 호스트 세이브에 들어가는 협동 세계 기록. 호스트가 같은 컴퓨터에서 다시 방을 열면 이 값으로 이어서 한다.
// 바닥 목재·가방·분쇄기 안 목재·숲 상태·플레이어 위치는 저장하지 않는다(다시 열면 처음부터).
public sealed class CoopWorldData
{
    // 팀 돈(협동 팀 지갑 Wood)
    public int Money { get; set; }

    public int Seeds { get; set; }

    // 강화 id → 단계(돈 강화와 씨앗 강화 모두)
    public Dictionary<string, int> UpgradeLevels { get; set; } = new();

    public int PrestigeCount { get; set; }

    // 이번 판에 벤 나무 수(REROOT 때 받을 씨앗)
    public int TreesFelled { get; set; }

    // REROOT 화면 중에 저장됐으면 다시 열었을 때도 REROOT 화면부터
    public bool IsRerooting { get; set; }

    /// <summary>팀 지갑·강화가 쓰는 SaveData 모양으로 바꾼다(Wallet.Load, UpgradeService.Load에 넘긴다).</summary>
    public SaveData ToSaveData()
    {
        return new SaveData
        {
            Wood = Money,
            Seeds = Seeds,
            UpgradeLevels = new Dictionary<string, int>(UpgradeLevels ?? new Dictionary<string, int>()),
        };
    }

    /// <summary>팀 지갑·강화가 Write한 SaveData와 판 기록으로 만든다.</summary>
    public static CoopWorldData From(SaveData _team, int _prestigeCount, int _treesFelled, bool _isRerooting)
    {
        return new CoopWorldData
        {
            Money = Math.Max(0, _team.Wood),
            Seeds = Math.Max(0, _team.Seeds),
            UpgradeLevels = new Dictionary<string, int>(_team.UpgradeLevels ?? new Dictionary<string, int>()),
            PrestigeCount = Math.Max(0, _prestigeCount),
            TreesFelled = Math.Max(0, _treesFelled),
            IsRerooting = _isRerooting,
        };
    }

    public CoopWorldData Clone()
    {
        return new CoopWorldData
        {
            Money = Money,
            Seeds = Seeds,
            UpgradeLevels = new Dictionary<string, int>(UpgradeLevels ?? new Dictionary<string, int>()),
            PrestigeCount = PrestigeCount,
            TreesFelled = TreesFelled,
            IsRerooting = IsRerooting,
        };
    }
}
