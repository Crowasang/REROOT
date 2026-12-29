using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 걷기 동작(Clip_Walk)을 치비 몸에 맞게 다시 굽는다. 메뉴: REROOT/Coop/Build Walk Clip.
// 원본(Art/Varco/Animations/Player/Anim_Chibi_Walk.fbx)은 사람 비율이라, 발이 큰 치비에서는 들어 올린 발의 발끝이 디딘 발보다 아래로 내려간다.
// 그러면 FootGrounder가 그 발끝에 맞춰 몸 전체를 약 10cm 들었다 놓아 걸을 때 덜덜 떨려 보인다.
// 그래서 한 바퀴를 촘촘히 돌며 (1) 발끝이 땅 밑으로 내려가지 않는 만큼만 발목을 펴고 (2) 디딘 발바닥을 한 높이에 맞춘 뒤(다리 IK) 근육 값으로 읽는다.
// 원본 FBX는 깃 밖이라 곡선을 Clip_Walk.anim에 남기고 애니메이터의 걷기 칸에 넣는다.
public static class WalkClipBuilder
{
    private const string SOURCE_PATH = "Assets/_Project/Art/Varco/Animations/Player/Anim_Chibi_Walk.fbx";
    private const string MODEL_PATH = "Assets/_Project/Art/Varco/Player/LowPoly/Player_LowPoly.fbx";
    private const string CLIP_PATH = "Assets/_Project/Animations/Player/Clip_Walk.anim";
    private const string CONTROLLER_PATH = "Assets/_Project/Animations/Player/PlayerAnimator.controller";
    private const string PLAYER_PATH = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const string LOCOMOTION = "Locomotion";
    private const int SAMPLES = 34;
    // 이만큼(도) 넘게 발끝이 내려간 발은 디딘 발로 보지 않는다.
    private const float FLAT_PITCH = 12f;
    private const float LIFTED_PITCH = 35f;
    // 들어 올린 발이 땅 위로 지나가는 여유와, 디딘 발로 보아 땅에 맞추는 범위(모델 크기 기준 m)
    private const float CLEARANCE = 0.012f;
    private const float CONTACT_RANGE = 0.025f;
    private const int PITCH_STEPS = 12;
    private static readonly float[] SMOOTH_WEIGHTS = { 0.0625f, 0.25f, 0.375f, 0.25f, 0.0625f };

    [MenuItem("REROOT/Coop/Build Walk Clip")]
    public static void Build()
    {
        AnimationClip _source = LoadSource();
        GameObject _model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH));
        // InstantiatePrefab은 열린 씬에 바뀜 표시를 남겨 저장 창이 뜨므로 쓰지 않는다.
        GameObject _player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PATH));
        try
        {
            FootGrounder _grounder = _player.GetComponentInChildren<FootGrounder>(true);
            AnimationClip _saved = Save(Bake(_source, _model, _grounder));
            UseInAnimator(_saved);
            Animator _body = PlantClipBuilder.FindBodyOrNull(_player);
            float _shift = LevelWithGround(_saved, _body, _grounder);
            AssetDatabase.SaveAssets();
            Debug.Log($"[WalkClipBuilder] {CLIP_PATH} 길이 {_saved.length:F2}초, 땅에 맞춘 높이 {_shift:F3}m");
        }
        finally
        {
            Object.DestroyImmediate(_model);
            Object.DestroyImmediate(_player);
        }
    }

    /// <summary>몸에 걷기 자세(한 바퀴 0~1)를 준다. 애니메이터의 걷기 섞기 값 그대로라 게임과 같은 동작이다.</summary>
    internal static void PoseWalk(Animator _body, float _normalizedTime)
    {
        _body.Rebind();
        _body.SetFloat("Speed", PlayerAnimationMath.WALK_RATIO);
        _body.Play(LOCOMOTION, _body.GetLayerIndex(LOCOMOTION), _normalizedTime);
        _body.Update(0f);
    }

    private static AnimationClip LoadSource()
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

    private static AnimationClip Bake(AnimationClip _source, GameObject _model, FootGrounder _grounder)
    {
        var _animator = _model.GetComponent<Animator>();
        FootSoles _soles = new(_grounder, _animator);
        Leg _left = new(_animator, _soles, true);
        Leg _right = new(_animator, _soles, false);
        float _ground = GroundHeight(_source, _model, _animator, _left, _right);

        string[] _names = HumanTrait.MuscleName;
        var _muscles = new AnimationCurve[_names.Length];
        for (int i = 0; i < _names.Length; i++)
        {
            _muscles[i] = new AnimationCurve();
        }

        var _root = new AnimationCurve[PlantClipBuilder.ROOT_CURVES.Length];
        for (int i = 0; i < _root.Length; i++)
        {
            _root[i] = new AnimationCurve();
        }

        var _pose = new HumanPose();
        using (var _handler = new HumanPoseHandler(_animator.avatar, _model.transform))
        {
            HumanPose[] _cycle = SmoothCycle(ReadCycle(_source, _model, _animator, _handler));
            for (int i = 0; i <= SAMPLES; i++)
            {
                float _time = _source.length * i / SAMPLES;
                // 마지막 키는 첫 자세와 같게 해 이어지는 곳이 튀지 않는다.
                _handler.SetHumanPose(ref _cycle[i % SAMPLES]);
                PutFeetOnGround(_left, _right, _ground);
                _handler.GetHumanPose(ref _pose);
                for (int m = 0; m < _names.Length; m++)
                {
                    _muscles[m].AddKey(_time, _pose.muscles[m]);
                }

                PlantClipBuilder.AddRootKeys(_root, _time, _pose);
            }
        }

        var _clip = new AnimationClip { name = "Clip_Walk", frameRate = SAMPLES / _source.length };
        for (int i = 0; i < _names.Length; i++)
        {
            // 손가락은 넣지 않는다(손가락은 Grip 레이어가 잡는다).
            if (!PlantClipBuilder.IsFinger(_names[i]))
            {
                _clip.SetCurve("", typeof(Animator), _names[i], _muscles[i]);
            }
        }

        for (int i = 0; i < _root.Length; i++)
        {
            _clip.SetCurve("", typeof(Animator), PlantClipBuilder.ROOT_CURVES[i], _root[i]);
        }

        var _settings = AnimationUtility.GetAnimationClipSettings(_clip);
        _settings.loopTime = true;
        _settings.loopBlendOrientation = true;
        _settings.loopBlendPositionY = true;
        _settings.loopBlendPositionXZ = true;
        _settings.keepOriginalOrientation = true;
        _settings.keepOriginalPositionY = true;
        _settings.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(_clip, _settings);
        return _clip;
    }

    private static HumanPose[] ReadCycle(AnimationClip _source, GameObject _model, Animator _animator, HumanPoseHandler _handler)
    {
        var _cycle = new HumanPose[SAMPLES];
        for (int i = 0; i < SAMPLES; i++)
        {
            Sample(_source, _model, _animator, _source.length * i / SAMPLES);
            _handler.GetHumanPose(ref _cycle[i]);
        }

        return _cycle;
    }

    // 원본에는 잘라 이은 자리에서 몸이 1cm쯤 튀는 곳이 있다. 한 바퀴를 고리로 보고 앞뒤 자세와 섞어 고르게 한다.
    private static HumanPose[] SmoothCycle(HumanPose[] _cycle)
    {
        var _smooth = new HumanPose[_cycle.Length];
        for (int i = 0; i < _cycle.Length; i++)
        {
            var _muscles = new float[_cycle[i].muscles.Length];
            Vector3 _position = Vector3.zero;
            Vector4 _rotation = Vector4.zero;
            Quaternion _center = _cycle[i].bodyRotation;
            for (int k = 0; k < SMOOTH_WEIGHTS.Length; k++)
            {
                HumanPose _near = _cycle[(i + k - SMOOTH_WEIGHTS.Length / 2 + _cycle.Length) % _cycle.Length];
                float _weight = SMOOTH_WEIGHTS[k];
                for (int m = 0; m < _muscles.Length; m++)
                {
                    _muscles[m] += _near.muscles[m] * _weight;
                }

                Quaternion _turn = _near.bodyRotation;
                float _sign = Quaternion.Dot(_center, _turn) < 0f ? -_weight : _weight;
                _position += _near.bodyPosition * _weight;
                _rotation += new Vector4(_turn.x, _turn.y, _turn.z, _turn.w) * _sign;
            }

            _rotation.Normalize();
            _smooth[i] = new HumanPose
            {
                muscles = _muscles,
                bodyPosition = _position,
                bodyRotation = new Quaternion(_rotation.x, _rotation.y, _rotation.z, _rotation.w),
            };
        }

        return _smooth;
    }

    // 원본 자세를 준다. SampleAnimation은 물체 자체도 옮기므로 물체는 원점으로 돌리고 몸(엉덩이)만 제자리에 둔다.
    private static void Sample(AnimationClip _source, GameObject _model, Animator _animator, float _time)
    {
        _model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        _source.SampleAnimation(_model, _time);
        Transform _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
        Vector3 _position = _hips.position;
        Quaternion _rotation = _hips.rotation;
        _model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        _hips.SetPositionAndRotation(_position, _rotation);
    }

    // 발끝을 땅 위로 올린 뒤 디딘 발을 땅에 맞춘다. 두 발 가운데 더 낮은 발은 언제나 땅에 닿게 해, 발을 바꿔 디딜 때 몸이 꺼지지 않는다.
    private static void PutFeetOnGround(Leg _left, Leg _right, float _ground)
    {
        float _leftContact = _left.RaiseToe(_ground);
        float _rightContact = _right.RaiseToe(_ground);
        float _leftIsLower = Mathf.SmoothStep(0f, 1f, 0.5f + (_right.Low() - _left.Low()) / CONTACT_RANGE);
        _left.PutDown(_ground, Mathf.Max(_leftContact, Mathf.Clamp01(_leftIsLower * 2f)));
        _right.PutDown(_ground, Mathf.Max(_rightContact, Mathf.Clamp01((1f - _leftIsLower) * 2f)));
    }

    // 땅 높이: 발바닥이 평평한 순간(디딘 발) 두 발 발바닥 높이의 평균
    private static float GroundHeight(AnimationClip _source, GameObject _model, Animator _animator, Leg _left, Leg _right)
    {
        float _sum = 0f;
        foreach (Leg _leg in new[] { _left, _right })
        {
            float _legSum = 0f;
            int _count = 0;
            for (int i = 0; i < SAMPLES; i++)
            {
                Sample(_source, _model, _animator, _source.length * i / SAMPLES);
                if (Mathf.Abs(_leg.Pitch()) < FLAT_PITCH * 0.5f)
                {
                    _legSum += _leg.Low();
                    _count++;
                }
            }

            _sum += _legSum / Mathf.Max(1, _count);
        }

        return _sum * 0.5f;
    }

    private static AnimationClip Save(AnimationClip _clip)
    {
        var _saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIP_PATH);
        if (_saved == null)
        {
            AssetDatabase.CreateAsset(_clip, CLIP_PATH);
            return _clip;
        }

        EditorUtility.CopySerialized(_clip, _saved);
        EditorUtility.SetDirty(_saved);
        return _saved;
    }

    // 애니메이터의 대기 ↔ 달리기 섞기에서 걷기 칸을 새 동작으로 바꾼다.
    private static void UseInAnimator(AnimationClip _clip)
    {
        var _controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
        foreach (AnimatorControllerLayer _layer in _controller.layers)
        {
            foreach (ChildAnimatorState _state in _layer.stateMachine.states)
            {
                if (_layer.name != LOCOMOTION || _state.state.motion is not BlendTree _tree)
                {
                    continue;
                }

                ChildMotion[] _children = _tree.children;
                for (int i = 0; i < _children.Length; i++)
                {
                    if (Mathf.Approximately(_children[i].threshold, PlayerAnimationMath.WALK_RATIO))
                    {
                        _children[i].motion = _clip;
                    }
                }

                _tree.children = _children;
                EditorUtility.SetDirty(_tree);
            }
        }

        EditorUtility.SetDirty(_controller);
    }

    // 플레이어 몸에서 디딘 발바닥이 땅(0)에 오게 몸 높이 곡선을 통째로 옮긴다(대기 ↔ 걷기로 섞일 때 몸이 오르내리지 않게).
    private static float LevelWithGround(AnimationClip _clip, Animator _body, FootGrounder _grounder)
    {
        FootSoles _soles = new(_grounder, _body);
        float _sum = 0f;
        for (int i = 0; i < SAMPLES; i++)
        {
            PoseWalk(_body, (float)i / SAMPLES);
            _sum += _soles.Lowest() - _body.transform.root.position.y;
        }

        float _shift = _sum / SAMPLES;
        var _binding = EditorCurveBinding.FloatCurve("", typeof(Animator), PlantClipBuilder.ROOT_CURVES[1]);
        AnimationCurve _height = AnimationUtility.GetEditorCurve(_clip, _binding);
        Keyframe[] _keys = _height.keys;
        for (int i = 0; i < _keys.Length; i++)
        {
            _keys[i].value -= _shift / (_body.humanScale * _body.transform.lossyScale.y);
        }

        _height.keys = _keys;
        AnimationUtility.SetEditorCurve(_clip, _binding, _height);
        return _shift;
    }

    // 다리 하나: 발목 각도와 발바닥 높이를 고친다.
    private class Leg
    {
        private readonly Transform _thigh;
        private readonly Transform _shin;
        private readonly Transform _foot;
        private readonly Quaternion _footRest;
        private readonly FootSoles _soles;
        private readonly bool _isLeft;

        // 쉬는 자세(발바닥이 평평한 T자세)일 때 만들어야 한다.
        public Leg(Animator _animator, FootSoles _soles, bool _isLeft)
        {
            this._soles = _soles;
            this._isLeft = _isLeft;
            _thigh = _animator.GetBoneTransform(_isLeft ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            _shin = _animator.GetBoneTransform(_isLeft ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            _foot = _animator.GetBoneTransform(_isLeft ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            _footRest = _foot.rotation;
        }

        public float Low() => _soles.Lowest(_isLeft);

        /// <summary>발끝이 올라간 각도(도). 내려가면 음수.</summary>
        public float Pitch() => Mathf.Asin(Mathf.Clamp(ToeDirection().y, -1f, 1f)) * Mathf.Rad2Deg;

        /// <summary>발끝이 땅 밑으로 내려가지 않게 발목을 편다(들어 올린 발은 조금 더 위로). 디딘 발에 가까운 정도(0~1)를 돌려준다.</summary>
        public float RaiseToe(float _ground)
        {
            float _lifted = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FLAT_PITCH, LIFTED_PITCH, -Pitch()));
            KeepSoleAbove(_ground + CLEARANCE * _lifted);
            return (1f - _lifted) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, CONTACT_RANGE, Low() - _ground)));
        }

        /// <summary>발바닥을 땅 쪽으로 _contact(0~1)만큼 옮긴다. 1이면 딱 닿는다.</summary>
        public void PutDown(float _ground, float _contact)
        {
            if (_contact > 0f)
            {
                MoveFoot(_foot.position + Vector3.down * ((Low() - _ground) * _contact));
            }
        }

        private Vector3 ToeDirection() => _foot.rotation * Quaternion.Inverse(_footRest) * Vector3.forward;

        // 발바닥이 _height 아래로 내려가면, 딱 그 높이가 될 때까지만 발목을 펴 발끝을 올린다.
        private void KeepSoleAbove(float _height)
        {
            if (Low() >= _height || Pitch() >= 0f)
            {
                return;
            }

            Quaternion _raw = _foot.rotation;
            Vector3 _toe = ToeDirection();
            Quaternion _flat = Quaternion.FromToRotation(_toe, new Vector3(_toe.x, 0f, _toe.z)) * _raw;
            float _min = 0f;
            float _max = 1f;
            for (int i = 0; i < PITCH_STEPS; i++)
            {
                float _middle = (_min + _max) * 0.5f;
                _foot.rotation = Quaternion.Slerp(_raw, _flat, _middle);
                if (Low() < _height)
                {
                    _min = _middle;
                }
                else
                {
                    _max = _middle;
                }
            }

            _foot.rotation = Quaternion.Slerp(_raw, _flat, _max);
        }

        // 발을 _target에 두고 허벅지·정강이를 맞춘다(무릎이 굽는 방향과 발 각도는 그대로).
        private void MoveFoot(Vector3 _target)
        {
            Quaternion _footRotation = _foot.rotation;
            float _upper = Vector3.Distance(_thigh.position, _shin.position);
            float _lower = Vector3.Distance(_shin.position, _foot.position);
            float _reach = Mathf.Clamp(Vector3.Distance(_thigh.position, _target), Mathf.Abs(_upper - _lower) + 0.001f, _upper + _lower - 0.0005f);

            Vector3 _toHip = (_thigh.position - _shin.position).normalized;
            Vector3 _toFoot = (_foot.position - _shin.position).normalized;
            Vector3 _axis = Vector3.Cross(_toHip, _toFoot).normalized;
            float _now = Vector3.Angle(_toHip, _toFoot);
            float _want = Mathf.Acos(Mathf.Clamp((_upper * _upper + _lower * _lower - _reach * _reach) / (2f * _upper * _lower), -1f, 1f)) * Mathf.Rad2Deg;
            _shin.rotation = Quaternion.AngleAxis(_want - _now, _axis) * _shin.rotation;
            _thigh.rotation = Quaternion.FromToRotation(_foot.position - _thigh.position, _target - _thigh.position) * _thigh.rotation;
            _foot.rotation = _footRotation;
        }
    }
}
