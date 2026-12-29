using UnityEditor;

// 개발용: 플레이 중 호스트에서 일꾼을 늘리고 줄인다(강화 카드 없이 시험).
public static class CrewDevMenu
{
    [MenuItem("REROOT/Dev/Crew +1")]
    private static void AddCrew()
    {
        CrewDirector.DevAddCrew(1);
    }

    [MenuItem("REROOT/Dev/Crew -1")]
    private static void RemoveCrew()
    {
        CrewDirector.DevAddCrew(-1);
    }

    [MenuItem("REROOT/Dev/Crew +1", true)]
    [MenuItem("REROOT/Dev/Crew -1", true)]
    private static bool IsPlaying()
    {
        return EditorApplication.isPlaying;
    }
}
