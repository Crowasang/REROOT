using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

// 일꾼 프리팹(Prefabs/Coop/CrewWorker)을 만든다. 몸은 VARCO 치비 나무꾼(CREW_MODEL, Humanoid)이고,
// 애니메이션 컨트롤러·베기 클립·도끼(오른손 AxeSocket)는 플레이어 것을 그대로 쓴다.
// VARCO 일꾼 모델이 생기면 몸 원본만 바꾸고 다시 실행한다.
public static class CrewWorkerPrefabBuilder
{
    private const string PLAYER_PREFAB = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const string BODY_SOURCE = "Body/ChibiBody";
    private const string CREW_MODEL = "Assets/_Project/Art/Varco/Crew/Crew_LowPoly.fbx";
    private const string CREW_MATERIAL = "Assets/_Project/Art/Varco/Crew/M_Crew_LowPoly.mat";
    private const string CREW_TEXTURE = "Assets/_Project/Art/Varco/Crew/Textures/Crew_LowPoly_base_color.png";
    // VARCO가 높은 메시에서 구운 노멀맵. 빼면 5,000삼각형의 각진 면(수염·모자 챙·옆얼굴)이 그대로 보인다.
    private const string AXE_SOCKET = "AxeSocket";
    // 플레이어(키 약 2.35)보다 조금 작은 약 2.0. 발바닥이 0에 오도록 BODY_OFFSET_Y로 맞춘다.
    private const float BODY_SCALE = 1.57f;
    private const float BODY_OFFSET_Y = 0f;
    private const string OUTPUT = "Assets/_Project/Prefabs/Coop/CrewWorker.prefab";
    // 베기 클립의 타격 순간(플레이어 휘두르기와 같은 50%).
    private const float HIT_TIME = 0.5f;
    private const string NETWORK_PREFABS = "Assets/DefaultNetworkPrefabs.asset";
    // 일꾼 전용 베기: 플레이어 베기를 복사해 오른팔을 덜 든다. VARCO 일꾼은 소매·몸통이 겹친 껍질이라
    // 팔을 높이 들면 어깨에서 두 면이 서로 파고들어 구겨져 보였다(가중치로는 안 고쳐짐, 2026-12-16).
    private const string CREW_CHOP_CLIP = "Assets/_Project/Animations/Crew/Clip_CrewChop.anim";
    private const string CREW_CONTROLLER = "Assets/_Project/Animations/Crew/CrewBodyAnimator.overrideController";
    private const string ARM_UP_MUSCLE = "Right Arm Down-Up";
    private const string ARM_TWIST_MUSCLE = "Right Arm Twist In-Out";
    // 팔 들기(+값)를 이 비율로 줄인다. 타격 순간(50%)은 0이라 그대로다.
    private const float ARM_UP_SCALE = 0.45f;
    // 팔 비틀기는 첫 키 값(쉬는 자세) 쪽으로 이 비율만 남긴다.
    private const float ARM_TWIST_SCALE = 0.6f;
    // 늘어뜨린 왼팔은 베기 내내 안쪽으로 크게 비틀려(-0.83) 타격 순간 뒤 어깨가 패였다 → 비틀기를 이 비율로(0 = 안 비틂).
    private const string LEFT_ARM_TWIST_MUSCLE = "Left Arm Twist In-Out";
    private const float LEFT_ARM_TWIST_SCALE = 0f;
    // 타격 순간 고개를 크게 숙이면(머리 끄덕 0.46) 모자 챙이 어깨 쪽으로 내려와 뒤 어깨 위가 어둡게 겹쳐 보였다 → 머리·목 끄덕임을 이 비율로(2026-12-17).
    private static readonly string[] NOD_MUSCLES = { "Head Nod Down-Up", "Neck Nod Down-Up" };
    private const float NOD_SCALE = 0.4f;

    [MenuItem("REROOT/Coop/Build Crew Worker")]
    public static void Build()
    {
        GameObject _player = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB);
        Transform _bodySource = _player.transform.Find(BODY_SOURCE);
        var _playerAnimator = _player.GetComponent<CoopPlayerAnimator>();
        AnimationClip _playerChopClip = new SerializedObject(_playerAnimator).FindProperty("_chopClip").objectReferenceValue as AnimationClip;
        AnimationClip _chopClip = BuildCrewChopClip(_playerChopClip);

        var _root = new GameObject("CrewWorker");
        _root.AddComponent<NetworkObject>();
        var _transform = _root.AddComponent<NetworkTransform>();
        ConfigureTransform(_transform);

        var _model = AssetDatabase.LoadAssetAtPath<GameObject>(CREW_MODEL);
        var _body = (GameObject)PrefabUtility.InstantiatePrefab(_model, _root.transform);
        _body.name = "Body";
        _body.transform.localPosition = new Vector3(0f, BODY_OFFSET_Y, 0f);
        _body.transform.localRotation = Quaternion.identity;
        _body.transform.localScale = Vector3.one * BODY_SCALE;
        Material _material = CrewMaterial(_bodySource.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
        Mesh _gameMesh = CrewMeshReducer.Build(_model);
        foreach (SkinnedMeshRenderer _renderer in _body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            _renderer.sharedMesh = _gameMesh;
            _renderer.sharedMaterial = _material;
            // 에디터 품질이 Very Low(뼈 1개만 따름)면 어깨·목 관절이 찢겨 보였다 → 품질 단계와 상관없이 뼈 4개를 따르게(2026-12-17).
            _renderer.quality = SkinQuality.Bone4;
        }

        Animator _playerBody = _bodySource.GetComponent<Animator>();
        Animator _bodyAnimator = _body.GetComponent<Animator>();
        _bodyAnimator.runtimeAnimatorController = BuildCrewController(_playerBody.runtimeAnimatorController, _playerChopClip, _chopClip);
        _bodyAnimator.applyRootMotion = false;
        // 화면 밖 일꾼은 뼈를 움직이지 않는다(베기 타이밍은 서버 시계라 애니와 무관).
        _bodyAnimator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        // 도끼 방향은 플레이어 베기 타격 순간에 맞춘다(일꾼 클립도 그 순간 팔은 같다).
        AttachAxe(_playerBody, _bodyAnimator, _playerChopClip, _model);

        var _animator = _root.AddComponent<CrewAnimator>();
        var _animatorObject = new SerializedObject(_animator);
        _animatorObject.FindProperty("_bodyAnimator").objectReferenceValue = _bodyAnimator;
        _animatorObject.FindProperty("_chopClip").objectReferenceValue = _chopClip;
        _animatorObject.ApplyModifiedPropertiesWithoutUndo();

        var _worker = _root.AddComponent<CrewWorker>();
        var _workerObject = new SerializedObject(_worker);
        _workerObject.FindProperty("_animator").objectReferenceValue = _animator;
        _workerObject.ApplyModifiedPropertiesWithoutUndo();

        GameObject _saved = PrefabUtility.SaveAsPrefabAsset(_root, OUTPUT);
        Object.DestroyImmediate(_root);
        RegisterNetworkPrefab(_saved);
        AssetDatabase.SaveAssets();
        Debug.Log($"[CrewWorkerPrefabBuilder] {OUTPUT} 만듦");
    }

    // 서버 권한, 위치와 Y 회전만, 보간.
    private static void ConfigureTransform(NetworkTransform _transform)
    {
        var _object = new SerializedObject(_transform);
        SetInt(_object, "AuthorityMode", 0);
        SetBool(_object, "SyncPositionX", true);
        SetBool(_object, "SyncPositionY", true);
        SetBool(_object, "SyncPositionZ", true);
        SetBool(_object, "SyncRotAngleX", false);
        SetBool(_object, "SyncRotAngleY", true);
        SetBool(_object, "SyncRotAngleZ", false);
        SetBool(_object, "SyncScaleX", false);
        SetBool(_object, "SyncScaleY", false);
        SetBool(_object, "SyncScaleZ", false);
        SetBool(_object, "Interpolate", true);
        _object.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(SerializedObject _object, string _name, bool _value)
    {
        SerializedProperty _property = _object.FindProperty(_name);
        if (_property != null)
        {
            _property.boolValue = _value;
        }
    }

    private static void SetInt(SerializedObject _object, string _name, int _value)
    {
        SerializedProperty _property = _object.FindProperty(_name);
        if (_property != null)
        {
            _property.intValue = _value;
        }
    }

    // 플레이어 재질(URP Lit)을 복사해 일꾼 텍스처만 바꾼다.
    private static Material CrewMaterial(Material _source)
    {
        var _material = AssetDatabase.LoadAssetAtPath<Material>(CREW_MATERIAL);
        if (_material == null)
        {
            _material = new Material(_source);
            AssetDatabase.CreateAsset(_material, CREW_MATERIAL);
        }

        var _texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CREW_TEXTURE);
        _material.SetTexture("_BaseMap", _texture);
        _material.SetTexture("_MainTex", _texture);
        // 노멀맵은 쓰지 않는다: 게임 조명에서 VARCO 잔주름이 물감 번진 얼룩처럼 보인다(플레이어와 같음, 2026-12-16).
        _material.SetTexture("_BumpMap", null);
        _material.DisableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(_material);
        return _material;
    }

    // 플레이어 오른손의 AxeSocket(도끼 포함)을 일꾼 오른손 뼈에 붙인다.
    // 두 몸은 손 뼈 축이 달라 로컬 값을 그대로 복사하면 도끼가 손 안에서 돌아가 날 옆면으로 찍는다.
    // 그래서 베기 타격 순간(클립 50%) 같은 휴머노이드 자세를 두 몸에 주고, 도끼의 세계 방향이 플레이어와 같도록
    // 일꾼 손 기준 회전·위치를 계산한다(애니는 그대로, 붙이는 값만 바꾼다).
    private static void AttachAxe(Animator _playerBody, Animator _crewBody, AnimationClip _chopClip, GameObject _crewModel)
    {
        Transform _socket = FindDeep(_playerBody.transform, "RightHand").Find(AXE_SOCKET);
        Transform _crewHand = FindDeep(_crewBody.transform, "RightHand");
        GameObject _copy = Object.Instantiate(_socket.gameObject, _crewHand);
        _copy.name = AXE_SOCKET;
        _copy.transform.localScale = _socket.localScale;

        // 측정용: 두 몸을 부모 없이 원점에 세운다(부모 밑에서는 HumanPoseHandler가 틀린다).
        GameObject _player = Object.Instantiate(_playerBody.gameObject);
        GameObject _crew = (GameObject)PrefabUtility.InstantiatePrefab(_crewModel);
        try
        {
            foreach (GameObject _body in new[] { _player, _crew })
            {
                _body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                _body.transform.localScale = Vector3.one;
            }

            Animator _playerAnimator = _player.GetComponent<Animator>();
            Animator _crewAnimator = _crew.GetComponent<Animator>();
            _chopClip.SampleAnimation(_player, _chopClip.length * HIT_TIME);
            var _pose = new HumanPose();
            new HumanPoseHandler(_playerAnimator.avatar, _player.transform).GetHumanPose(ref _pose);
            new HumanPoseHandler(_crewAnimator.avatar, _crew.transform).SetHumanPose(ref _pose);

            Transform _playerHand = FindDeep(_player.transform, "RightHand");
            Transform _measuredHand = FindDeep(_crew.transform, "RightHand");
            Transform _playerSocket = _playerHand.Find(AXE_SOCKET);
            Quaternion _axeWorld = _playerSocket.rotation;
            _copy.transform.localRotation = Quaternion.Inverse(_measuredHand.rotation) * _axeWorld;

            // 손잡이 쥐는 자리: 플레이어에서 손 → 소켓 방향을 그대로, 길이는 지금 일꾼 손에서의 길이(크기 비율)를 유지한다.
            Vector3 _offsetWorld = _playerSocket.position - _playerHand.position;
            float _length = Vector3.Scale(_socket.localPosition, _crewHand.lossyScale).magnitude;
            Vector3 _direction = _offsetWorld.sqrMagnitude > 1e-8f ? _offsetWorld.normalized : Vector3.zero;
            Vector3 _localDirection = Quaternion.Inverse(_measuredHand.rotation) * _direction;
            Vector3 _scale = _crewHand.lossyScale;
            _copy.transform.localPosition = new Vector3(_localDirection.x / _scale.x, _localDirection.y / _scale.y, _localDirection.z / _scale.z) * _length;
        }
        finally
        {
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_crew);
        }
    }

    // 플레이어 베기를 복사해 오른팔 들기·비틀기만 줄인 일꾼 전용 클립을 만든다(길이·타격 순간은 같다).
    private static AnimationClip BuildCrewChopClip(AnimationClip _source)
    {
        EnsureFolder(System.IO.Path.GetDirectoryName(CREW_CHOP_CLIP).Replace('\\', '/'));
        var _clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CREW_CHOP_CLIP);
        if (_clip == null)
        {
            _clip = new AnimationClip();
            AssetDatabase.CreateAsset(_clip, CREW_CHOP_CLIP);
        }

        EditorUtility.CopySerialized(_source, _clip);
        _clip.name = System.IO.Path.GetFileNameWithoutExtension(CREW_CHOP_CLIP);
        foreach (EditorCurveBinding _binding in AnimationUtility.GetCurveBindings(_clip))
        {
            bool _isUp = _binding.propertyName == ARM_UP_MUSCLE;
            bool _isTwist = _binding.propertyName == ARM_TWIST_MUSCLE;
            bool _isLeftTwist = _binding.propertyName == LEFT_ARM_TWIST_MUSCLE;
            bool _isNod = System.Array.IndexOf(NOD_MUSCLES, _binding.propertyName) >= 0;
            if (!_isUp && !_isTwist && !_isLeftTwist && !_isNod)
            {
                continue;
            }

            AnimationCurve _curve = AnimationUtility.GetEditorCurve(_clip, _binding);
            Keyframe[] _keys = _curve.keys;
            float _rest = _keys.Length > 0 ? _keys[0].value : 0f;
            for (int _i = 0; _i < _keys.Length; _i++)
            {
                float _value = _keys[_i].value;
                float _slopeScale = 1f;
                if (_isUp && _value > 0f)
                {
                    _value *= ARM_UP_SCALE;
                    _slopeScale = ARM_UP_SCALE;
                }
                else if (_isTwist)
                {
                    _value = _rest + (_value - _rest) * ARM_TWIST_SCALE;
                    _slopeScale = ARM_TWIST_SCALE;
                }
                else if (_isLeftTwist)
                {
                    _value *= LEFT_ARM_TWIST_SCALE;
                    _slopeScale = LEFT_ARM_TWIST_SCALE;
                }
                else if (_isNod)
                {
                    _value *= NOD_SCALE;
                    _slopeScale = NOD_SCALE;
                }

                _keys[_i].value = _value;
                _keys[_i].inTangent *= _slopeScale;
                _keys[_i].outTangent *= _slopeScale;
            }

            _curve.keys = _keys;
            AnimationUtility.SetEditorCurve(_clip, _binding, _curve);
        }

        EditorUtility.SetDirty(_clip);
        return _clip;
    }

    // 플레이어 몸 컨트롤러와 같은 상태·클립을 쓰되 베기만 일꾼 클립으로 바꾼 오버라이드 컨트롤러.
    private static RuntimeAnimatorController BuildCrewController(RuntimeAnimatorController _playerController, AnimationClip _playerChop, AnimationClip _crewChop)
    {
        RuntimeAnimatorController _baseController = _playerController is AnimatorOverrideController _playerOverride
            ? _playerOverride.runtimeAnimatorController
            : _playerController;
        var _controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(CREW_CONTROLLER);
        if (_controller == null)
        {
            _controller = new AnimatorOverrideController(_baseController);
            AssetDatabase.CreateAsset(_controller, CREW_CONTROLLER);
        }

        _controller.runtimeAnimatorController = _baseController;
        var _overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
        if (_playerController is AnimatorOverrideController _source)
        {
            _source.GetOverrides(_overrides);
        }
        else
        {
            foreach (AnimationClip _original in _baseController.animationClips)
            {
                _overrides.Add(new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(_original, null));
            }
        }

        for (int _i = 0; _i < _overrides.Count; _i++)
        {
            AnimationClip _original = _overrides[_i].Key;
            AnimationClip _current = _overrides[_i].Value != null ? _overrides[_i].Value : _original;
            if (_current == _playerChop)
            {
                _overrides[_i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(_original, _crewChop);
            }
        }

        _controller.ApplyOverrides(_overrides);
        EditorUtility.SetDirty(_controller);
        return _controller;
    }

    private static void EnsureFolder(string _path)
    {
        if (AssetDatabase.IsValidFolder(_path))
        {
            return;
        }

        string _parent = System.IO.Path.GetDirectoryName(_path).Replace('\\', '/');
        EnsureFolder(_parent);
        AssetDatabase.CreateFolder(_parent, System.IO.Path.GetFileName(_path));
    }

    private static Transform FindDeep(Transform _parent, string _name)
    {
        foreach (Transform _child in _parent.GetComponentsInChildren<Transform>(true))
        {
            if (_child.name == _name)
            {
                return _child;
            }
        }

        return null;
    }

    private static void RegisterNetworkPrefab(GameObject _prefab)
    {
        var _list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NETWORK_PREFABS);
        if (_list == null || _list.Contains(_prefab))
        {
            return;
        }

        _list.Add(new NetworkPrefab { Prefab = _prefab });
        EditorUtility.SetDirty(_list);
    }
}
