using R3;

// 쿨타임이 있는 플레이어 스킬(목재 순간이동 Q, 정화의 물결 R). HUD 스킬 칸이 읽는다.
public interface ICooldownSkill
{
    /// <summary>모든 화면용. 스킬이 열렸는지(호스트가 정한다)</summary>
    ReadOnlyReactiveProperty<bool> IsUnlockedView { get; }

    /// <summary>모든 화면용. 다시 쓸 수 있게 되는 서버 시각(NetworkManager.ServerTime 기준)</summary>
    ReadOnlyReactiveProperty<double> ReadyAtView { get; }
}
