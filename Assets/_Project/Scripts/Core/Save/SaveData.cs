using System.Collections.Generic;

// 파일로 저장되는 내용. 필드를 바꿀 때는 CURRENT_VERSION을 올리고 SaveService.Migrate에 옛 버전 변환을 추가한다.
public sealed class SaveData
{
    // 2: 세계수의 씨앗, 환생 횟수, 이번 회차에 번 목재 추가
    // 3: 설정(언어, 배경음·효과음 볼륨) 추가
    // 4: 협동 세계 기록(호스트 세이브) 추가
    // 5: 익힌 조작(움직이기·베기 안내를 한 번만) 추가
    // 6: 프레임 제한, 그래픽 품질 추가
    // 7: 전체 음량, 마우스 감도, 상하 반전, 시야각, 화면 흔들림 추가
    // 8: 베기 방식, 창이 뒤에 있을 때 음소거, 밝기, 바꾼 키 추가
    public const int CURRENT_VERSION = 8;

    public int Version { get; set; } = CURRENT_VERSION;
    public long Wood { get; set; }

    // 세계수의 씨앗(환생 재화). 환생해도 남는다.
    public int Seeds { get; set; }

    // 강화 id → 단계(목재 강화와 씨앗 영구 강화 모두)
    public Dictionary<string, int> UpgradeLevels { get; set; } = new();

    // 설정. 언어는 "en" / "ko", 비어 있으면 시스템 언어로 정한다. 볼륨은 0~1(옛 세이브에 없으면 1).
    public string Language { get; set; }
    public float MusicVolume { get; set; } = 1f;
    public float SfxVolume { get; set; } = 1f;
    // 초당 프레임 제한(0 = 모니터 주사율까지). 직접 고른 그래픽 품질은 GraphicsQuality 숫자, -1이면 안 골라 켤 때마다 그래픽 카드를 보고 정한다.
    public int FrameLimit { get; set; } = FrameRatePolicy.DEFAULT_LIMIT;
    public int PickedQuality { get; set; } = -1;
    public float MasterVolume { get; set; } = 1f;
    public float MouseSensitivity { get; set; } = ViewSettingsPolicy.DEFAULT_SENSITIVITY;
    public bool IsLookInverted { get; set; }
    public float FieldOfView { get; set; } = ViewSettingsPolicy.DEFAULT_FOV;
    public bool HasScreenShake { get; set; } = true;
    public bool IsChopToggle { get; set; }
    public bool IsMutedInBackground { get; set; }
    public float Brightness { get; set; } = ViewSettingsPolicy.DEFAULT_BRIGHTNESS;
    // 바꾼 키만: 조작 이름(KeyAction) → Input System 경로
    public Dictionary<string, string> KeyBindings { get; set; } = new();

    // 이 컴퓨터의 플레이어가 익힌 조작. 익혔으면 퀘스트 칸이 그 키를 다시 알려 주지 않는다.
    public bool HasMoved { get; set; }
    public bool HasSwung { get; set; }
    public bool HasOpenedMap { get; set; }
    public bool HasSeenMapHint { get; set; }

    // 호스트 세이브: 협동 세계 기록(돈·씨앗·강화·환생 횟수·이번 판 나무 수). 옛 세이브에 없으면 빈 세계.
    // 위의 Wood·Seeds·UpgradeLevels는 예전 1인 모드 값이라 협동에서는 쓰지 않는다.
    public CoopWorldData CoopWorld { get; set; } = new();
}
