using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

// 일꾼 프리팹(Prefabs/Coop/CrewWorker)을 만든다. 몸은 BODY_SOURCE(지금은 플레이어 몸을 주황으로 물들인 임시 몸)에서 복사한다.
// VARCO 일꾼 모델이 생기면 몸 원본만 바꾸고 다시 실행한다.
public static class CrewWorkerPrefabBuilder
{
    private const string PLAYER_PREFAB = "Assets/_Project/Prefabs/Coop/CoopPlayer.prefab";
    private const string BODY_SOURCE = "Body/ChibiBody";
    private const string OUTPUT = "Assets/_Project/Prefabs/Coop/CrewWorker.prefab";
    private const string TEMP_MATERIAL = "Assets/_Project/Art/Materials/M_CrewTemp.mat";
    private const string NETWORK_PREFABS = "Assets/DefaultNetworkPrefabs.asset";
    private static readonly Color TEMP_TINT = new(1f, 0.62f, 0.35f, 1f);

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

        GameObject _body = Object.Instantiate(_bodySource.gameObject, _root.transform);
        _body.name = "Body";
        _body.transform.localPosition = _bodySource.localPosition;
        _body.transform.localRotation = _bodySource.localRotation;
        foreach (SkinnedMeshRenderer _renderer in _body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            _renderer.sharedMaterial = TempMaterial(_renderer.sharedMaterial);
        }

        var _animator = _root.AddComponent<CrewAnimator>();
        var _animatorObject = new SerializedObject(_animator);
        _animatorObject.FindProperty("_bodyAnimator").objectReferenceValue = _body.GetComponent<Animator>();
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

    private static Material TempMaterial(Material _source)
    {
        var _material = AssetDatabase.LoadAssetAtPath<Material>(TEMP_MATERIAL);
        if (_material == null)
        {
            _material = new Material(_source);
            AssetDatabase.CreateAsset(_material, TEMP_MATERIAL);
        }

        _material.SetColor("_BaseColor", TEMP_TINT);
        EditorUtility.SetDirty(_material);
        return _material;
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
