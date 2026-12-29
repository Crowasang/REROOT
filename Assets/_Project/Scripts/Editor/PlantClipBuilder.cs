using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 엔딩에서 씨앗을 심는 동작(Clip_Plant)을 Blender에서 만든 애니에서 가져온다. 메뉴: REROOT/Coop/Build Plant Clip.
// 원본: ArtSource/Scripts/plant/make_plant_anim.py → Art/Varco/Animations/Player/Anim_Chibi_Plant.fbx(IK로 잡은 무릎 꿇기 자세).
// 동작: 오른발을 뒤로 빼며 오른무릎을 꿇고(왼무릎은 세우고 왼손을 얹음) 오른손으로 앞 땅을 짚어 심은 뒤 일어선다.
// 심는 사람은 도끼를 땅에 내려놓아(Carry·Grip 레이어를 끔) 두 손이 빈다.
// 다 만든 뒤 씨앗을 놓는 순간(PlantMoment) 오른손이 땅을 짚는 곳을 재서 EndingSettings의 서는 곳(앞·오른쪽)에 넣는다: 씨앗이 손 아래에 놓인다.
// Blender를 거치면 뼈대 경로(Armature 노드)·뼈 길이가 조금 달라 유니티 자동 리타깃이 틀어진다.
// 그래서 원본을 일반(Generic)으로 들여와 프레임마다 뼈의 "쉬는 자세 대비 회전"을 플레이어 모델에 옮기고, 그 자세를 근육 값으로 읽는다.
// 원본 0프레임은 T자세(기준), 동작은 그 다음 프레임부터다(들여온 기본 자세는 T자세가 아니다).
// FBX는 Art/Varco(공유 안 함)라 곡선을 Clip_Plant.anim에 남긴다. 다리까지 움직이므로 몸 전체인 Locomotion 레이어에 Plant 상태로 넣는다.
public static class PlantClipBuilder
{
    private const string SOURCE_PATH = "Assets/_Project/Art/Varco/Animations/Player/Anim_Chibi_Plant.fbx";
    private const string TARGET_MODEL_PATH = "Assets/_Project/Art/Varco/Player/LowPoly/Player_LowPoly.fbx";
    private const string CLIP_PATH = "Assets/_Project/Animations/Player/Clip_Plant.anim";
    private const string CONTROLLER_PATH = "Assets/_Project/Animations/Player/PlayerAnimator.controller";
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/EndingSettings_01_Default.asset";
    private const string PLAYER_PATH = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const string BODY_NAME = "ChibiBody";
    private const int GROUND_PASSES = 2;
    private static readonly string[] AXE_LAYERS = { "Carry", "Grip" };
    private const string LOCOMOTION_LAYER = "Locomotion";
    private const string IDLE_STATE = "Idle";
    public const string PLANT_STATE = "Plant";
    private const float FRAME_RATE = 30f;
    private const float REST_SECONDS = 1f / FRAME_RATE;
    private const float LENGTH_TOLERANCE = 0.05f;
    internal static readonly string[] ROOT_CURVES = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };

    [MenuItem("REROOT/Coop/Build Plant Clip")]
    public static void Build()
    {
        ConfigureSource();
        AnimationClip _source = LoadSourceClip();
        var _settings = AssetDatabase.LoadAssetAtPath<EndingSettings>(SETTINGS_PATH);
        if (Mathf.Abs(_source.length - REST_SECONDS - _settings.PlantSeconds) > LENGTH_TOLERANCE)
        {
            Debug.LogWarning($"[PlantClipBuilder] 원본 길이 {_source.length - REST_SECONDS:F2}초가 EndingSettings.PlantSeconds {_settings.PlantSeconds:F2}초와 다르다.");
        }

        GameObject _sourceBody = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SOURCE_PATH));
        GameObject _targetBody = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(TARGET_MODEL_PATH));
        try
        {
            AnimationClip _saved = SaveClip(Retarget(_source, _sourceBody, _targetBody));
            var _controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
            AddPlantState(_controller, _saved);
            GroundClip(_saved);
            MeasureReach(_settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlantClipBuilder] {CLIP_PATH} 길이 {_saved.length:F2}초, {PLANT_STATE} 상태를 {LOCOMOTION_LAYER} 레이어에 넣었다.");
        }
        finally
        {
            Object.DestroyImmediate(_sourceBody);
            Object.DestroyImmediate(_targetBody);
        }
    }

    // 원본은 일반 애니로 들여온다(아바타 없이 파일의 뼈 그대로).
    private static void ConfigureSource()
    {
        var _importer = (ModelImporter)AssetImporter.GetAtPath(SOURCE_PATH);
        if (_importer == null)
        {
            throw new System.InvalidOperationException($"{SOURCE_PATH}가 없다. ArtSource/Scripts/plant/make_plant_anim.py를 Blender로 먼저 돌린다.");
        }

        _importer.animationType = ModelImporterAnimationType.Generic;
        _importer.importAnimation = true;
        ModelImporterClipAnimation[] _clips = _importer.defaultClipAnimations;
        foreach (var _clip in _clips)
        {
            _clip.name = PLANT_STATE;
            _clip.loopTime = false;
        }

        _importer.clipAnimations = _clips;
        _importer.SaveAndReimport();
    }

    private static AnimationClip LoadSourceClip()
    {
        foreach (Object _asset in AssetDatabase.LoadAllAssetsAtPath(SOURCE_PATH))
        {
            if (_asset is AnimationClip _clip && !_clip.name.StartsWith("__preview__"))
            {
                return _clip;
            }
        }

        throw new System.InvalidOperationException($"{SOURCE_PATH}에 애니메이션이 없다.");
    }

    private static AnimationClip Retarget(AnimationClip _source, GameObject _sourceBody, GameObject _targetBody)
    {
        var _animator = _targetBody.GetComponent<Animator>();
        List<(Transform Source, Transform Target)> _pairs = PairBones(_animator, _sourceBody.transform);
        Transform _sourceHips = FindByName(_sourceBody.transform, _animator.GetBoneTransform(HumanBodyBones.Hips).name);
        Transform _targetHips = _animator.GetBoneTransform(HumanBodyBones.Hips);

        // 두 모델 다 쉬는 자세(T자세)일 때를 기준으로 잡는다. 원본은 0프레임, 플레이어 모델은 파일 그대로.
        _source.SampleAnimation(_sourceBody, 0f);
        Quaternion _align = Basis(_animator, _targetBody.transform, null) * Quaternion.Inverse(Basis(_animator, _sourceBody.transform, _pairs));
        float _scale = BodyHeight(_animator, null) / BodyHeight(_animator, _pairs);
        var _sourceRest = new Quaternion[_pairs.Count];
        var _targetRest = new Quaternion[_pairs.Count];
        for (int i = 0; i < _pairs.Count; i++)
        {
            _sourceRest[i] = _pairs[i].Source.rotation;
            _targetRest[i] = _pairs[i].Target.rotation;
        }

        Vector3 _sourceHipsRest = _sourceHips.position;
        Vector3 _targetHipsRest = _targetHips.position;

        string[] _names = HumanTrait.MuscleName;
        var _muscleCurves = new AnimationCurve[_names.Length];
        for (int i = 0; i < _names.Length; i++)
        {
            _muscleCurves[i] = new AnimationCurve();
        }

        var _rootCurves = new AnimationCurve[ROOT_CURVES.Length];
        for (int i = 0; i < _rootCurves.Length; i++)
        {
            _rootCurves[i] = new AnimationCurve();
        }

        var _handler = new HumanPoseHandler(_animator.avatar, _targetBody.transform);
        try
        {
            int _frames = Mathf.RoundToInt((_source.length - REST_SECONDS) * FRAME_RATE);
            var _pose = new HumanPose();
            for (int f = 0; f <= _frames; f++)
            {
                float _time = f / FRAME_RATE;
                _source.SampleAnimation(_sourceBody, REST_SECONDS + _time);
                // 부모부터 세계 회전을 맞춘다(쌍은 깊이 순으로 정렬돼 있다).
                for (int i = 0; i < _pairs.Count; i++)
                {
                    Quaternion _delta = _pairs[i].Source.rotation * Quaternion.Inverse(_sourceRest[i]);
                    _pairs[i].Target.rotation = _align * _delta * Quaternion.Inverse(_align) * _targetRest[i];
                }

                _targetHips.position = _targetHipsRest + _align * (_sourceHips.position - _sourceHipsRest) * _scale;
                _handler.GetHumanPose(ref _pose);
                for (int i = 0; i < _names.Length; i++)
                {
                    _muscleCurves[i].AddKey(_time, _pose.muscles[i]);
                }

                AddRootKeys(_rootCurves, _time, _pose);
            }

        }
        finally
        {
            _handler.Dispose();
        }

        var _clip = new AnimationClip { name = "Clip_Plant", frameRate = FRAME_RATE };
        for (int i = 0; i < _names.Length; i++)
        {
            // 손가락은 넣지 않는다(손가락은 Grip 레이어가 잡는다).
            if (!IsFinger(_names[i]))
            {
                _clip.SetCurve("", typeof(Animator), _names[i], _muscleCurves[i]);
            }
        }

        for (int i = 0; i < ROOT_CURVES.Length; i++)
        {
            _clip.SetCurve("", typeof(Animator), ROOT_CURVES[i], _rootCurves[i]);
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

    // 휴머노이드 뼈마다 같은 이름의 원본 뼈를 짝짓고, 부모가 먼저 오게 깊이 순으로 정렬한다.
    private static List<(Transform Source, Transform Target)> PairBones(Animator _animator, Transform _sourceRoot)
    {
        var _pairs = new List<(Transform Source, Transform Target)>();
        for (int b = 0; b < (int)HumanBodyBones.LastBone; b++)
        {
            Transform _target = _animator.GetBoneTransform((HumanBodyBones)b);
            Transform _source = _target != null ? FindByName(_sourceRoot, _target.name) : null;
            if (_source != null)
            {
                _pairs.Add((_source, _target));
            }
        }

        _pairs.Sort((a, c) => Depth(a.Target).CompareTo(Depth(c.Target)));
        return _pairs;
    }

    // 몸 방향 기준: 위 = 엉덩이→머리, 옆 = 왼손→오른손. _pairs가 있으면 원본 쪽 뼈로 잰다.
    private static Quaternion Basis(Animator _animator, Transform _root, List<(Transform Source, Transform Target)> _pairs)
    {
        Vector3 _up = Bone(_animator, HumanBodyBones.Head, _pairs).position - Bone(_animator, HumanBodyBones.Hips, _pairs).position;
        Vector3 _side = Bone(_animator, HumanBodyBones.RightHand, _pairs).position - Bone(_animator, HumanBodyBones.LeftHand, _pairs).position;
        Vector3 _forward = Vector3.Cross(_side, _up);
        return Quaternion.LookRotation(_forward, _up);
    }

    private static float BodyHeight(Animator _animator, List<(Transform Source, Transform Target)> _pairs)
    {
        return (Bone(_animator, HumanBodyBones.Head, _pairs).position - Bone(_animator, HumanBodyBones.LeftFoot, _pairs).position).magnitude;
    }

    private static Transform Bone(Animator _animator, HumanBodyBones _bone, List<(Transform Source, Transform Target)> _pairs)
    {
        Transform _target = _animator.GetBoneTransform(_bone);
        if (_pairs == null)
        {
            return _target;
        }

        foreach (var _pair in _pairs)
        {
            if (_pair.Target == _target)
            {
                return _pair.Source;
            }
        }

        throw new System.InvalidOperationException($"원본에 {_bone} 뼈({_target.name})가 없다.");
    }

    private static Transform FindByName(Transform _root, string _name)
    {
        foreach (Transform _bone in _root.GetComponentsInChildren<Transform>(true))
        {
            if (_bone.name == _name)
            {
                return _bone;
            }
        }

        return null;
    }

    private static int Depth(Transform _bone)
    {
        int _depth = 0;
        for (Transform t = _bone; t.parent != null; t = t.parent)
        {
            _depth++;
        }

        return _depth;
    }

    // 땅에 붙인다: 실제 플레이어 몸에 프레임마다 자세를 주고, 몸 겉면의 가장 낮은 점이 땅(0)에 닿도록 몸 높이 곡선을 옮긴다.
    // 이 동작은 언제나 무언가(발, 무릎, 손)가 땅에 닿아 있어서 프레임마다 맞춰도 된다. 옮겨 온 몸 비율이 원본과 달라 생기는 뜸·파묻힘을 없앤다.
    private static void GroundClip(AnimationClip _clip)
    {
        var _player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PATH));
        try
        {
            Animator _body = FindBody(_player);
            float _toCurve = 1f / (_body.humanScale * _body.transform.lossyScale.y);
            var _binding = EditorCurveBinding.FloatCurve("", typeof(Animator), ROOT_CURVES[1]);
            float _worst = 0f;
            for (int _pass = 0; _pass < GROUND_PASSES; _pass++)
            {
                AnimationCurve _height = AnimationUtility.GetEditorCurve(_clip, _binding);
                Keyframe[] _keys = _height.keys;
                _worst = 0f;
                for (int i = 0; i < _keys.Length; i++)
                {
                    float _low = LowestPoint(_body, _keys[i].time / _clip.length);
                    _worst = Mathf.Max(_worst, Mathf.Abs(_low));
                    _keys[i].value -= _low * _toCurve;
                }

                _height.keys = _keys;
                AnimationUtility.SetEditorCurve(_clip, _binding, _height);
            }

            Debug.Log($"[PlantClipBuilder] 땅에 붙이기: 마지막으로 고친 높이 최대 {_worst:F3}m");
        }
        finally
        {
            Object.DestroyImmediate(_player);
        }
    }

    private static Animator FindBody(GameObject _player)
    {
        Animator _body = FindBodyOrNull(_player);
        if (_body == null)
        {
            throw new System.InvalidOperationException($"{PLAYER_PATH}에 {BODY_NAME}이 없다.");
        }

        return _body;
    }

    /// <summary>플레이어 프리팹의 몸(ChibiBody) Animator, 없으면 null(테스트가 몸 모델 없는 컴퓨터에서 건너뛸 때).</summary>
    internal static Animator FindBodyOrNull(GameObject _player)
    {
        foreach (var _animator in _player.GetComponentsInChildren<Animator>(true))
        {
            if (_animator.name == BODY_NAME)
            {
                return _animator;
            }
        }

        return null;
    }

    // 심기 자세(정규화 시간)를 몸에 준다. 게임에서처럼 도끼 든 팔 레이어는 끈다.
    private static void PoseAt(Animator _body, float _normalizedTime)
    {
        _body.Rebind();
        foreach (string _layerName in AXE_LAYERS)
        {
            _body.SetLayerWeight(_body.GetLayerIndex(_layerName), 0f);
        }

        _body.Play(PLANT_STATE, _body.GetLayerIndex(LOCOMOTION_LAYER), _normalizedTime);
        _body.Update(0f);
    }

    // 몸 겉면의 정점(세계 좌표)을 모두 돈다.
    private static void ForEachVertex(Animator _body, System.Action<Vector3> _visit)
    {
        var _mesh = new Mesh();
        try
        {
            foreach (var _skin in _body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!_skin.gameObject.activeInHierarchy)
                {
                    continue;
                }

                _skin.BakeMesh(_mesh, true);
                foreach (Vector3 _vertex in _mesh.vertices)
                {
                    _visit(_skin.transform.TransformPoint(_vertex));
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(_mesh);
        }
    }

    // 심기 자세(정규화 시간)일 때 몸 겉면의 가장 낮은 점이 플레이어 발밑(최상위 위치)에서 얼마나 높은지(m).
    private static float LowestPoint(Animator _body, float _normalizedTime)
    {
        PoseAt(_body, _normalizedTime);
        float _low = float.MaxValue;
        ForEachVertex(_body, _point => _low = Mathf.Min(_low, _point.y));
        return _low - _body.transform.root.position.y;
    }

    /// <summary>심기 자세(정규화 시간)에서 오른손이 땅을 짚는 점(세계 좌표): 손목 둘레(아래팔 길이 안)의 가장 낮은 정점.</summary>
    internal static Vector3 HandContact(Animator _body, float _normalizedTime)
    {
        PoseAt(_body, _normalizedTime);
        Vector3 _wrist = _body.GetBoneTransform(HumanBodyBones.RightHand).position;
        float _reach = Vector3.Distance(_wrist, _body.GetBoneTransform(HumanBodyBones.RightLowerArm).position);
        Vector3 _contact = _wrist;
        float _low = float.MaxValue;
        ForEachVertex(_body, _point =>
        {
            if (Vector3.Distance(_point, _wrist) <= _reach && _point.y < _low)
            {
                _low = _point.y;
                _contact = _point;
            }
        });
        return _contact;
    }

    // 씨앗을 놓는 순간 오른손이 짚는 곳을 재서 EndingSettings의 서는 곳(앞·오른쪽 거리)에 넣는다 → 씨앗이 손 아래에 놓인다.
    private static void MeasureReach(EndingSettings _settings)
    {
        var _player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PATH));
        try
        {
            _player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 _hand = HandContact(FindBody(_player), _settings.PlantMoment);
            var _serialized = new SerializedObject(_settings);
            _serialized.FindProperty("_planterStandOff").floatValue = _hand.z;
            _serialized.FindProperty("_planterStandSide").floatValue = _hand.x;
            _serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_settings);
            Debug.Log($"[PlantClipBuilder] 씨앗 놓는 순간 오른손: 앞 {_hand.z:F3}m, 오른쪽 {_hand.x:F3}m, 높이 {_hand.y:F3}m → EndingSettings에 넣었다.");
        }
        finally
        {
            Object.DestroyImmediate(_player);
        }
    }

    internal static void AddRootKeys(AnimationCurve[] _curves, float _time, HumanPose _pose)
    {
        _curves[0].AddKey(_time, _pose.bodyPosition.x);
        _curves[1].AddKey(_time, _pose.bodyPosition.y);
        _curves[2].AddKey(_time, _pose.bodyPosition.z);
        _curves[3].AddKey(_time, _pose.bodyRotation.x);
        _curves[4].AddKey(_time, _pose.bodyRotation.y);
        _curves[5].AddKey(_time, _pose.bodyRotation.z);
        _curves[6].AddKey(_time, _pose.bodyRotation.w);
    }

    internal static bool IsFinger(string _name)
    {
        return _name.Contains("Thumb") || _name.Contains("Index") || _name.Contains("Middle")
            || _name.Contains("Ring") || _name.Contains("Little");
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
