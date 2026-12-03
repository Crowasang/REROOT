using R3;

// 분쇄기 범위. 내 플레이어가 들어 있는지만 알린다(HUD 안내용).
public interface IGrindZone
{
    ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange { get; }
}
