// 씨앗 HUD(골드 옆 씨앗 칸, 유물 발견 알림, 씨앗 날아가기, 첫 유물 Tab 안내). 받은 값을 보여주기만 한다.
public interface IRelicHudView
{
    /// <summary>씨앗 칸. 한 번 보이면 프레젠터가 계속 보이게 한다.</summary>
    void SetSeeds(int _seeds, bool _isVisible);

    /// <summary>화면 가운데 "유물 발견! 씨앗 +N" 알림.</summary>
    void ShowFound(int _seeds);

    /// <summary>씨앗 아이콘이 가운데에서 씨앗 칸으로 날아간다.</summary>
    void PlaySeedFly(int _icons);

    /// <summary>첫 유물: Tab → 씨앗 탭에서 씨앗으로 영구 강화를 살 수 있다는 안내.</summary>
    void ShowFirstHint();
}
