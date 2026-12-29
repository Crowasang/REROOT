using UnityEditor;

// 개발용: 플레이 중 호스트의 팀 골드를 10배로(적어도 +10,000). 강화를 바로 사 보며 체감을 확인할 때 쓴다.
public static class DevGoldMenu
{
    [MenuItem("REROOT/Dev/Gold x10")]
    private static void TimesTen()
    {
        TeamMoneySync.DevTimesTenGold();
    }

    [MenuItem("REROOT/Dev/Gold x10", true)]
    private static bool IsPlaying()
    {
        return EditorApplication.isPlaying;
    }
}
