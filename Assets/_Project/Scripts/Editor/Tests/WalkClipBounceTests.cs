using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 걷기 동작: 디딘 발을 땅에 붙이면(FootGrounder) 몸이 발 높이만큼 오르내린다. 디딘 발 높이가 들쭉날쭉하면 걸을 때 덜덜 떨려 보인다.
// 실제 애니메이터와 플레이어 프리팹으로 한 바퀴를 재 본다. 몸 모델(Art/Varco, 공유 안 함)이 없으면 건너뛴다.
public class WalkClipBounceTests
{
    private const string PLAYER_PATH = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const int SAMPLES = 48;
    private const float MAX_BOUNCE = 0.035f;
    private const float MAX_STEP = 0.006f;

    [Test]
    public void Head_StaysLevelWhileWalkingWithFeetOnGround()
    {
        GameObject _player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PATH));
        try
        {
            Animator _body = PlantClipBuilder.FindBodyOrNull(_player);
            if (_body == null || _body.avatar == null || !_body.avatar.isHuman)
            {
                Assert.Ignore("몸 모델(Art/Varco)이 없어 건너뛴다.");
            }

            FootSoles _soles = new(_player.GetComponentInChildren<FootGrounder>(true), _body);
            var _heights = new float[SAMPLES];
            float _low = float.MaxValue;
            float _high = float.MinValue;
            for (int i = 0; i < SAMPLES; i++)
            {
                WalkClipBuilder.PoseWalk(_body, (float)i / SAMPLES);
                _heights[i] = _body.GetBoneTransform(HumanBodyBones.Head).position.y - _soles.Lowest();
                _low = Mathf.Min(_low, _heights[i]);
                _high = Mathf.Max(_high, _heights[i]);
            }

            float _step = 0f;
            for (int i = 0; i < SAMPLES; i++)
            {
                _step = Mathf.Max(_step, Mathf.Abs(_heights[(i + 1) % SAMPLES] - _heights[i]));
            }

            Assert.Less(_high - _low, MAX_BOUNCE, $"걷는 동안 머리 높이 {_low:F3}~{_high:F3}m");
            Assert.Less(_step, MAX_STEP, "한 번에 튀지 않아야 한다(한 바퀴의 1/48마다)");
        }
        finally
        {
            Object.DestroyImmediate(_player);
        }
    }
}
