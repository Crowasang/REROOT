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
    private const string AXE_SOCKET = "AxeSocket";
    // 플레이어(키 약 2.35)보다 조금 작은 약 2.0. 발바닥이 0에 오도록 BODY_OFFSET_Y로 맞춘다.
    private const float BODY_SCALE = 1.57f;
    private const float BODY_OFFSET_Y = 0f;
    private const string OUTPUT = "Assets/_Project/Prefabs/Coop/CrewWorker.prefab";
    private const string NETWORK_PREFABS = "Assets/DefaultNetworkPrefabs.asset";

    [MenuItem("REROOT/Coop/Build Crew Worker")]
    public static void Build()
    {
        GameObject _player = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB);
        Transform _bodySource = _player.transform.Find(BODY_SOURCE);
        var _playerAnimator = _player.GetComponent<CoopPlayerAnimator>();
        AnimationClip _chopClip = new SerializedObject(_playerAnimator).FindProperty("_chopClip").objectReferenceValue as AnimationClip;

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
        foreach (SkinnedMeshRenderer _renderer in _body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            _renderer.sharedMaterial = _material;
        }

        Animator _playerBody = _bodySource.GetComponent<Animator>();
        Animator _bodyAnimator = _body.GetComponent<Animator>();
        _bodyAnimator.runtimeAnimatorController = _playerBody.runtimeAnimatorController;
        _bodyAnimator.applyRootMotion = false;
        // 화면 밖 일꾼은 뼈를 움직이지 않는다(베기 타이밍은 서버 시계라 애니와 무관).
        _bodyAnimator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        AttachAxe(_playerBody, _bodyAnimator);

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
        EditorUtility.SetDirty(_material);
        return _material;
    }

    // 플레이어 오른손의 AxeSocket(도끼 포함)을 일꾼 오른손 뼈에 같은 자리로 복사한다(두 몸 모두 VARCO 같은 뼈대).
    private static void AttachAxe(Animator _playerBody, Animator _crewBody)
    {
        Transform _playerHand = FindDeep(_playerBody.transform, "RightHand");
        Transform _socket = _playerHand.Find(AXE_SOCKET);
        Transform _crewHand = FindDeep(_crewBody.transform, "RightHand");
        GameObject _copy = Object.Instantiate(_socket.gameObject, _crewHand);
        _copy.name = AXE_SOCKET;
        _copy.transform.localPosition = _socket.localPosition;
        _copy.transform.localRotation = _socket.localRotation;
        _copy.transform.localScale = _socket.localScale;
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
