using NUnit.Framework;
using UnityEditor;

// 협동 설정: 세계수가 100만 번째 나무라 숲 나무는 목표보다 1그루 적다.
public class CoopSettingsTests
{
    private const string PATH = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";

    [Test]
    public void ForestTreeCount_IsGoalMinusWorldTree()
    {
        CoopSettings _settings = AssetDatabase.LoadAssetAtPath<CoopSettings>(PATH);

        Assert.AreEqual(1000000, _settings.TreeGoal);
        Assert.AreEqual(999999, _settings.ForestTreeCount);
    }
}
