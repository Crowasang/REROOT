using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 심는 동작과 심는 자리: 씨앗을 놓는 순간 오른손이 씨앗 자리 땅에 닿아야 한다(허공에 심지 않게).
// 실제 클립(Clip_Plant)과 플레이어 프리팹으로 확인한다. 몸 모델(Art/Varco, 공유 안 함)이 없으면 건너뛴다.
public class PlantClipReachTests
{
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/EndingSettings_01_Default.asset";
    private const string PLAYER_PATH = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const float REACH_TOLERANCE = 0.05f;
    private const float GROUND_TOLERANCE = 0.03f;

    [Test]
    public void RightHand_TouchesPlantPointAtPlantMoment()
    {
        var _settings = AssetDatabase.LoadAssetAtPath<EndingSettings>(SETTINGS_PATH);
        var _player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PATH));
        try
        {
            Animator _body = PlantClipBuilder.FindBodyOrNull(_player);
            if (_body == null || _body.avatar == null || !_body.avatar.isHuman)
            {
                Assert.Ignore("몸 모델(Art/Varco)이 없어 건너뛴다.");
            }

            Vector3 _front = Vector3.forward;
            Vector3 _plant = new(3f, 0f, -2f);
            Vector3 _stand = EndingStage.PlanterStand(_plant, _front, _settings);
            _player.transform.SetPositionAndRotation(_stand, Quaternion.LookRotation(EndingStage.PlanterLook(_stand, _front) - _stand));

            Vector3 _hand = PlantClipBuilder.HandContact(_body, _settings.PlantMoment);

            Assert.Less(new Vector2(_hand.x - _plant.x, _hand.z - _plant.z).magnitude, REACH_TOLERANCE, $"손 {_hand}, 씨앗 자리 {_plant}");
            Assert.Less(_hand.y - _stand.y, GROUND_TOLERANCE, "손이 땅에 닿아야 한다");
        }
        finally
        {
            Object.DestroyImmediate(_player);
        }
    }
}
