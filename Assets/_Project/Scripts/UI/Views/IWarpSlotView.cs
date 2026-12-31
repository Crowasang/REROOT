// 쿨타임 스킬 칸(HUD 왼쪽 아래 모서리).
public interface IWarpSlotView
{
    /// <summary>칸 구석에 적는 키 이름.</summary>
    void SetKey(string _label);

    /// <summary>열렸을 때만 보인다. _shade(0~1)만큼 어둡게 덮고(시계 방향으로 밝아진다), 남은 초가 0보다 크면 숫자로 보인다.</summary>
    void SetWarp(bool _isVisible, int _secondsLeft, float _shade);
}
