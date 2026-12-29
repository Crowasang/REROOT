using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

// 호스트 세이브에 들어가는 협동 세계 기록. 호스트가 같은 컴퓨터에서 다시 방을 열면 이 값으로 이어서 한다.
// 숲은 seed·쓰러짐 비트·맞은 나무 체력(ForestSaveData)으로 저장한다. 분쇄기 안 목재(GrinderWood)도 저장한다. 바닥 목재·가방·플레이어 위치는 저장하지 않는다.
public sealed class CoopWorldData
{
    // 팀 돈(협동 팀 지갑 Wood)
    public long Money { get; set; }

    public int Seeds { get; set; }

    // 강화 id → 단계(돈 강화와 씨앗 강화 모두)
    public Dictionary<string, int> UpgradeLevels { get; set; } = new();

    // 옛 환생 횟수(환생이 없어져 새로 쓰지 않는다. 옛 세이브의 "이어할 게 있는지" 판단에만 읽는다)
    public int PrestigeCount { get; set; }

    // 벤 나무 수(HUD "N / 1M")
    public int TreesFelled { get; set; }

    // 옛 REROOT 화면 중 저장(새로 쓰지 않는다. 읽으면 베는 중으로 이어간다)
    public bool IsRerooting { get; set; }

    // 이 세계에서 놀았던 시간(초, 호스트가 방을 연 동안)
    public double PlaySeconds { get; set; }

    // 100만 그루를 다 베어 엔딩을 봤는지(다시 열면 엔딩 창 없이 엔딩 뒤 상태로 이어간다)
    public bool HasSeenEnding { get; set; }

    // 숲 나무를 다 베어 세계수를 기다리는 중이었는지(다시 열면 안개 없이 열린 벽 앞에서 이어간다. 세계수 맞은 횟수는 저장하지 않는다)
    public bool IsCleared { get; set; }

    // 튜토리얼 진행(팀 공용): 지금 단계 번호(단계 수와 같으면 다 끝남)와 그 단계에서 센 양
    public int TutorialStep { get; set; }

    public int TutorialProgress { get; set; }

    // 분쇄기 안에서 갈리기를 기다리던 목재 양(다시 열면 이어서 간다)
    public int GrinderWood { get; set; }

    // 숲 상태(없으면 다시 열 때 새 숲)
    public ForestSaveData Forest { get; set; }

    /// <summary>
    /// 다시 열 때 이어받을 이번 판 벤 수. 저장된 숲을 이어 깔 수 없으면(숲 없음·배치 버전 다름) 숲이 새로 깔리므로 0.
    /// 벤 수는 쓰러진 나무 수와 같아야 HUD "N / 1M"이 실제 숲과 맞는다.
    /// </summary>
    public int RestoredTreesFelled(int _layoutVersion)
    {
        return IsForestKept(_layoutVersion) ? Math.Max(0, TreesFelled) : 0;
    }

    /// <summary>다시 열 때 "숲을 다 벴음"으로 이어받을지. 저장된 숲을 이어 깔 수 없으면 숲이 새로 깔리므로 false.</summary>
    public bool RestoredCleared(int _layoutVersion)
    {
        return IsCleared && IsForestKept(_layoutVersion);
    }

    private bool IsForestKept(int _layoutVersion)
    {
        return Forest != null && Forest.LayoutVersion == _layoutVersion && !string.IsNullOrEmpty(Forest.FelledBits);
    }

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

    /// <summary>팀 지갑·강화가 Write한 SaveData와 벤 나무 수로 만든다.</summary>
    public static CoopWorldData From(SaveData _team, int _treesFelled)
    {
        return new CoopWorldData
        {
            Money = Math.Max(0L, _team.Wood),
            Seeds = Math.Max(0, _team.Seeds),
            UpgradeLevels = new Dictionary<string, int>(_team.UpgradeLevels ?? new Dictionary<string, int>()),
            TreesFelled = Math.Max(0, _treesFelled),
        };
    }

    /// <summary>이어할 게 있는지(타이틀 접속 창이 Continue·New Game을 보일지). 저장하지 않는 계산 값.</summary>
    [JsonIgnore]
    public bool HasProgress =>
        Money > 0 || Seeds > 0 || PrestigeCount > 0 || TreesFelled > 0 || PlaySeconds > 0
        || IsRerooting || HasSeenEnding || IsCleared || Forest != null
        || (UpgradeLevels != null && UpgradeLevels.Values.Any(_level => _level > 0));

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
            PlaySeconds = PlaySeconds,
            HasSeenEnding = HasSeenEnding,
            GrinderWood = GrinderWood,
            IsCleared = IsCleared,
            TutorialStep = TutorialStep,
            TutorialProgress = TutorialProgress,
            Forest = Forest?.Clone(),
        };
    }
}
