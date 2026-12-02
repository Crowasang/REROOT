using System.Collections.Generic;

// 파일로 저장되는 내용. 필드를 바꿀 때는 CURRENT_VERSION을 올리고 SaveService.Migrate에 옛 버전 변환을 추가한다.
public sealed class SaveData
{
    // 2: 세계수의 씨앗, 환생 횟수, 이번 회차에 번 목재 추가
    // 3: 설정(언어, 배경음·효과음 볼륨) 추가
    public const int CURRENT_VERSION = 3;

    public int Version { get; set; } = CURRENT_VERSION;
    public int Wood { get; set; }

    // 세계수의 씨앗(환생 재화). 환생해도 남는다.
    public int Seeds { get; set; }

    // 강화 id → 단계(목재 강화와 씨앗 영구 강화 모두)
    public Dictionary<string, int> UpgradeLevels { get; set; } = new();

    // 환생: 지금까지 한 횟수와 이번 회차에 번 목재(다음 환생 조건)
    public int PrestigeCount { get; set; }
    public int RunWoodEarned { get; set; }

    // 누적 기록. 엔딩 화면, 업적에 쓴다.
    public int TotalTreesFelled { get; set; }
    public int TotalSessions { get; set; }

    // 설정. 언어는 "en" / "ko", 비어 있으면 시스템 언어로 정한다. 볼륨은 0~1(옛 세이브에 없으면 1).
    public string Language { get; set; }
    public float MusicVolume { get; set; } = 1f;
    public float SfxVolume { get; set; } = 1f;
}
