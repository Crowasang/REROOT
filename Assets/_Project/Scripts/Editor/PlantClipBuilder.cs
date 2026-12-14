using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 엔딩에서 씨앗을 심는 동작(Clip_Plant)을 근육 값으로 만든다. 메뉴: REROOT/Coop/Build Plant Clip.
// 서기 자세는 지금 Idle 첫 프레임에서 읽고, 키 자세마다 발이 제자리(땅)에 남도록 몸 위치를 맞춘다.
// 다리까지 움직이므로 상체만 덮는 Action 레이어가 아니라 몸 전체인 Locomotion 레이어에 Plant 상태로 넣는다.
// 오른손은 도끼를 들고 있어(Carry·Grip 레이어) 왼손으로 심는다.
public static class PlantClipBuilder
{
    private const string CLIP_PATH = "Assets/_Project/Animations/Player/Clip_Plant.anim";
    private const string CONTROLLER_PATH = "Assets/_Project/Animations/Player/PlayerAnimator.controller";
    private const string PLAYER_PATH = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/EndingSettings_01_Default.asset";
    private const string BODY_NAME = "ChibiBody";
    private const string LOCOMOTION_LAYER = "Locomotion";
    private const string IDLE_STATE = "Idle";
    public const string PLANT_STATE = "Plant";
    private const int FOOT_FIX_STEPS = 6;

    // 쪼그려 앉기: 허벅지 앞으로, 무릎 굽힘, 살짝 벌림.
    private static readonly Dictionary<string, float> CROUCH = new()
    {
        { "Left Upper Leg Front-Back", 0.75f }, { "Right Upper Leg Front-Back", 0.75f },
        { "Left Lower Leg Stretch", -0.85f }, { "Right Lower Leg Stretch", -0.85f },
        { "Left Upper Leg In-Out", 0.2f }, { "Right Upper Leg In-Out", 0.2f },
        { "Left Foot Up-Down", 0.3f }, { "Right Foot Up-Down", 0.3f },
        { "Spine Front-Back", 0.35f }, { "Chest Front-Back", 0.2f },
    };

    // 왼손을 땅으로: 상체를 더 숙이고 왼팔을 앞·아래로 뻗는다.
    private static readonly Dictionary<string, float> REACH = new()
    {
        { "Spine Front-Back", 0.7f }, { "Chest Front-Back", 0.5f }, { "UpperChest Front-Back", 0.3f },
        { "Left Shoulder Down-Up", -0.4f },
        { "Left Arm Down-Up", -0.7f }, { "Left Arm Front-Back", 0.7f },
        { "Left Forearm Stretch", 0.95f }, { "Left Hand Down-Up", -0.4f },
        { "Head Nod Down-Up", -0.4f },
    };

    // 키 시각(0~1)과 자세. 서기 → 쪼그려 앉기 → 손 뻗기(심는 순간, EndingSettings.PlantMoment 근처) → 손 거두기 → 서기.
    private static readonly (float Time, Dictionary<string, float>[] Layers)[] KEYS =
    {
        (0f, new Dictionary<string, float>[0]),
        (0.35f, new[] { CROUCH }),
        (0.55f, new[] { CROUCH, REACH }),
        (0.75f, new[] { CROUCH }),
        (1f, new Dictionary<string, float>[0]),
    };

    [MenuItem("REROOT/Coop/Build Plant Clip")]
    public static void Build()
    {
        var _settings = AssetDatabase.LoadAssetAtPath<EndingSettings>(SETTINGS_PATH);
        var _controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
        AnimationClip _idle = FindIdleClip(_controller);
        GameObject _body = InstantiateBody();
        try
        {
            AnimationClip _clip = BuildClip(_body, _idle, _settings.PlantSeconds);
            AnimationClip _saved = SaveClip(_clip);
            AddPlantState(_controller, _saved);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlantClipBuilder] {CLIP_PATH} 길이 {_saved.length:F2}초, {PLANT_STATE} 상태를 {LOCOMOTION_LAYER} 레이어에 넣었다.");
        }
        finally
        {
            Object.DestroyImmediate(_body);
        }
    }

    private static AnimationClip FindIdleClip(AnimatorController _controller)
    {
        foreach (var _layer in _controller.layers)
        {
            if (_layer.name != LOCOMOTION_LAYER)
            {
                continue;
            }

            foreach (var _state in _layer.stateMachine.states)
            {
                if (_state.state.name == IDLE_STATE)
                {
                    return (AnimationClip)_state.state.motion;
                }
            }
        }

        throw new System.InvalidOperationException($"{LOCOMOTION_LAYER} 레이어에 {IDLE_STATE} 상태가 없다.");
    }

    private static GameObject InstantiateBody()
    {
        var _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PATH);
        foreach (var _animator in _prefab.GetComponentsInChildren<Animator>(true))
        {
            if (_animator.name == BODY_NAME)
            {
                var _copy = Object.Instantiate(_animator.gameObject);
                _copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                return _copy;
            }
        }

        throw new System.InvalidOperationException($"{PLAYER_PATH}에 {BODY_NAME}이 없다.");
    }

    private static AnimationClip BuildClip(GameObject _body, AnimationClip _idle, float _length)
    {
        var _animator = _body.GetComponent<Animator>();
        _idle.SampleAnimation(_body, 0f);
        var _handler = new HumanPoseHandler(_animator.avatar, _body.transform);
        try
        {
            var _stand = new HumanPose();
            _handler.GetHumanPose(ref _stand);
            Transform _leftFoot = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform _rightFoot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Vector3 _feet = FeetPoint(_leftFoot, _rightFoot);

            string[] _names = HumanTrait.MuscleName;
            var _muscleCurves = new AnimationCurve[_names.Length];
            for (int i = 0; i < _names.Length; i++)
            {
                _muscleCurves[i] = new AnimationCurve();
            }

            var _rootCurves = new AnimationCurve[7];
            for (int i = 0; i < _rootCurves.Length; i++)
            {
                _rootCurves[i] = new AnimationCurve();
            }

            foreach (var _key in KEYS)
            {
                HumanPose _pose = Compose(_stand, _key.Layers);
                PlantFeet(_handler, ref _pose, _leftFoot, _rightFoot, _feet);
                float _time = _key.Time * _length;
                for (int i = 0; i < _names.Length; i++)
                {
                    _muscleCurves[i].AddKey(_time, _pose.muscles[i]);
                }

                AddRootKeys(_rootCurves, _time, _pose);
            }

            var _clip = new AnimationClip { name = "Clip_Plant" };
            for (int i = 0; i < _names.Length; i++)
            {
                if (IsFinger(_names[i]))
                {
                    continue;
                }

                Smooth(_muscleCurves[i]);
                _clip.SetCurve("", typeof(Animator), _names[i], _muscleCurves[i]);
            }

            string[] _rootNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            for (int i = 0; i < _rootNames.Length; i++)
            {
                Smooth(_rootCurves[i]);
                _clip.SetCurve("", typeof(Animator), _rootNames[i], _rootCurves[i]);
            }

            // 루트 움직임은 몸에 남기고(Bake Into Pose) 물체는 옮기지 않는다. 한 번만 재생한다.
            var _clipSettings = AnimationUtility.GetAnimationClipSettings(_clip);
            _clipSettings.loopTime = false;
            _clipSettings.loopBlendOrientation = true;
            _clipSettings.loopBlendPositionY = true;
            _clipSettings.loopBlendPositionXZ = true;
            _clipSettings.keepOriginalOrientation = true;
            _clipSettings.keepOriginalPositionY = true;
            _clipSettings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(_clip, _clipSettings);
            return _clip;
        }
        finally
        {
            _handler.Dispose();
        }
    }

    private static HumanPose Compose(HumanPose _stand, Dictionary<string, float>[] _layers)
    {
        var _pose = _stand;
        _pose.muscles = (float[])_stand.muscles.Clone();
        foreach (var _layer in _layers)
        {
            foreach (var _pair in _layer)
            {
                int _index = System.Array.IndexOf(HumanTrait.MuscleName, _pair.Key);
                if (_index < 0)
                {
                    throw new System.InvalidOperationException($"근육 이름이 없다: {_pair.Key}");
                }

                _pose.muscles[_index] = _pair.Value;
            }
        }

        return _pose;
    }

    // 다리를 굽히면 발이 떠오르므로, 발 사이 점이 서기 자세 자리에 오도록 몸을 여러 번 옮긴다.
    private static void PlantFeet(HumanPoseHandler _handler, ref HumanPose _pose, Transform _leftFoot, Transform _rightFoot, Vector3 _target)
    {
        for (int i = 0; i < FOOT_FIX_STEPS; i++)
        {
            _handler.SetHumanPose(ref _pose);
            _pose.bodyPosition += _target - FeetPoint(_leftFoot, _rightFoot);
        }

        _handler.SetHumanPose(ref _pose);
    }

    // 발 사이 가운데(가로·앞뒤)와 더 낮은 발 높이.
    private static Vector3 FeetPoint(Transform _leftFoot, Transform _rightFoot)
    {
        Vector3 _middle = (_leftFoot.position + _rightFoot.position) * 0.5f;
        return new Vector3(_middle.x, Mathf.Min(_leftFoot.position.y, _rightFoot.position.y), _middle.z);
    }

    private static void AddRootKeys(AnimationCurve[] _curves, float _time, HumanPose _pose)
    {
        _curves[0].AddKey(_time, _pose.bodyPosition.x);
        _curves[1].AddKey(_time, _pose.bodyPosition.y);
        _curves[2].AddKey(_time, _pose.bodyPosition.z);
        _curves[3].AddKey(_time, _pose.bodyRotation.x);
        _curves[4].AddKey(_time, _pose.bodyRotation.y);
        _curves[5].AddKey(_time, _pose.bodyRotation.z);
        _curves[6].AddKey(_time, _pose.bodyRotation.w);
    }

    // 손가락 곡선은 근육 이름과 다른 이름을 써서 넣지 않는다(오른손가락은 Grip 레이어가 잡는다).
    private static bool IsFinger(string _name)
    {
        return _name.Contains("Thumb") || _name.Contains("Index") || _name.Contains("Middle")
            || _name.Contains("Ring") || _name.Contains("Little");
    }

    // 키 사이를 부드럽게(가속·감속) 잇는다.
    private static void Smooth(AnimationCurve _curve)
    {
        for (int i = 0; i < _curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(_curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(_curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
    }

    private static AnimationClip SaveClip(AnimationClip _clip)
    {
        var _existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIP_PATH);
        if (_existing == null)
        {
            AssetDatabase.CreateAsset(_clip, CLIP_PATH);
            return _clip;
        }

        // 이미 있으면 내용만 바꿔 GUID(컨트롤러 연결)를 지킨다.
        EditorUtility.CopySerialized(_clip, _existing);
        _existing.name = "Clip_Plant";
        EditorUtility.SetDirty(_existing);
        return _existing;
    }

    private static void AddPlantState(AnimatorController _controller, AnimationClip _clip)
    {
        AnimatorControllerLayer _layer = null;
        foreach (var _candidate in _controller.layers)
        {
            if (_candidate.name == LOCOMOTION_LAYER)
            {
                _layer = _candidate;
            }
        }

        AnimatorStateMachine _machine = _layer.stateMachine;
        AnimatorState _idle = null;
        AnimatorState _plant = null;
        foreach (var _child in _machine.states)
        {
            if (_child.state.name == IDLE_STATE)
            {
                _idle = _child.state;
            }
            else if (_child.state.name == PLANT_STATE)
            {
                _plant = _child.state;
            }
        }

        if (_plant == null)
        {
            _plant = _machine.AddState(PLANT_STATE, new Vector3(300f, 200f, 0f));
        }

        _plant.motion = _clip;
        _plant.writeDefaultValues = true;
        foreach (var _old in _plant.transitions)
        {
            _plant.RemoveTransition(_old);
        }

        // 다 심으면 대기로 돌아간다. 걷기·달리기로는 대기의 기존 전환이 넘긴다.
        AnimatorStateTransition _back = _plant.AddTransition(_idle);
        _back.hasExitTime = true;
        _back.exitTime = 1f;
        _back.duration = 0.25f;
        _back.hasFixedDuration = true;
        EditorUtility.SetDirty(_controller);
    }
}
