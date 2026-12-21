using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 게임 대표 그림(KeyArt)과 앱 아이콘을 넣는다. 그림은 VARCO로 뽑아 Art/Varco/UI에 있다(git 밖).
// 메뉴 REROOT/Build Title Key Art: 열린 TitleScene의 메인 화면 뒤에 그림을 깐다. 다시 돌리면 새로 만든다. 씬 저장은 직접 한다.
// 메뉴 REROOT/Set App Icon: 빌드한 게임의 아이콘을 바꾼다(ProjectSettings가 바뀐다).
// 메뉴 REROOT/Set Splash Screen: 켤 때 Unity 로고 대신 대표 그림 위에 앱 아이콘을 보인다(ProjectSettings가 바뀐다).
// 로딩 화면(LoadingScreenBuilder)과 메인 화면(TitleSceneBuilder)도 Create로 같은 그림을 깐다.
public static class KeyArtBuilder
{
    public const float TITLE_DIM = 0.4f;
    public const float LOADING_DIM = 0.55f;

    private const string KEY_ART_PATH = "Assets/_Project/Art/Varco/UI/KeyArt_01_Forest.png";
    private const string ICON_PATH = "Assets/_Project/Art/Varco/UI/AppIcon_01_AxeSprout.png";
    private const string TEXT_MATERIAL_PATH = "Assets/_Project/Art/UI/M_Text_01_KeyArt.mat";
    private const string ROOT_NAME = "KeyArt";
    private static readonly Color DIM_COLOR = new(0.02f, 0.05f, 0.03f);

    [MenuItem("REROOT/Build Title Key Art")]
    public static void BuildTitle()
    {
        TitlePanel _title = Object.FindFirstObjectByType<TitlePanel>(FindObjectsInactive.Include);
        if (_title == null)
        {
            Debug.LogError("[대표 그림] TitleScene을 열고 돌린다");
            return;
        }

        Transform _old = _title.transform.Find(ROOT_NAME);
        if (_old != null)
        {
            Object.DestroyImmediate(_old.gameObject);
        }

        Create(_title.transform, TITLE_DIM);
        MakeReadable(_title.transform.Find("Logo").GetComponent<TMP_Text>());
        EditorSceneManager.MarkSceneDirty(_title.gameObject.scene);
        Debug.Log("[대표 그림] 메인 화면에 깔았다. 씬을 저장한다.");
    }

    [MenuItem("REROOT/Set App Icon")]
    public static void SetAppIcon()
    {
        if (AssetImporter.GetAtPath(ICON_PATH) is not TextureImporter _importer)
        {
            Debug.LogError($"[앱 아이콘] 그림이 없다: {ICON_PATH}");
            return;
        }

        // 작은 크기로 줄여 쓰므로 압축으로 뭉개지지 않게 한다.
        _importer.textureCompression = TextureImporterCompression.Uncompressed;
        _importer.mipmapEnabled = false;
        _importer.SaveAndReimport();

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_PATH) }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("[앱 아이콘] 기본 아이콘을 바꿨다.");
    }

    [MenuItem("REROOT/Set Splash Screen")]
    public static void SetSplashScreen()
    {
        // 시작 화면 로고는 스프라이트만 받는다. 앱 아이콘으로도 그대로 쓸 수 있다.
        if (AssetImporter.GetAtPath(ICON_PATH) is TextureImporter _importer && _importer.textureType != TextureImporterType.Sprite)
        {
            _importer.textureType = TextureImporterType.Sprite;
            _importer.spriteImportMode = SpriteImportMode.Single;
            _importer.SaveAndReimport();
        }

        Sprite _background = LoadSprite();
        Sprite _logo = AssetDatabase.LoadAssetAtPath<Sprite>(ICON_PATH);
        if (_background == null || _logo == null)
        {
            Debug.LogError("[시작 화면] 대표 그림이나 앱 아이콘을 못 읽었다");
            return;
        }

        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
        PlayerSettings.SplashScreen.background = _background;
        PlayerSettings.SplashScreen.backgroundColor = DIM_COLOR;
        PlayerSettings.SplashScreen.overlayOpacity = 0.35f;
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
        PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, _logo) };
        AssetDatabase.SaveAssets();
        Debug.Log($"[시작 화면] Unity 로고 숨김={!PlayerSettings.SplashScreen.showUnityLogo}, 대표 그림+앱 아이콘으로 바꿨다.");
    }

    /// <summary>부모 맨 뒤에 그림을 깔고 그 위를 _dim만큼 어둡게 덮는다. 화면 비율이 달라도 빈 곳 없이 채운다.</summary>
    public static void Create(Transform _parent, float _dim)
    {
        Sprite _sprite = LoadSprite();
        if (_sprite == null)
        {
            Debug.LogWarning($"[대표 그림] 그림이 없어 배경색만 쓴다: {KEY_ART_PATH}");
            return;
        }

        GameObject _root = EditorUiFactory.CreateChild(ROOT_NAME, _parent);
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        _root.transform.SetAsFirstSibling();

        GameObject _picture = EditorUiFactory.CreateChild("Picture", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_picture.transform);
        Image _image = _picture.AddComponent<Image>();
        _image.sprite = _sprite;
        _image.raycastTarget = false;
        AspectRatioFitter _fitter = _picture.AddComponent<AspectRatioFitter>();
        _fitter.aspectRatio = _sprite.rect.width / _sprite.rect.height;
        _fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        GameObject _shade = EditorUiFactory.CreateChild("Shade", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_shade.transform);
        Image _shadeImage = _shade.AddComponent<Image>();
        _shadeImage.color = new Color(DIM_COLOR.r, DIM_COLOR.g, DIM_COLOR.b, _dim);
        _shadeImage.raycastTarget = false;
    }

    /// <summary>그림 위 큰 글자에 어두운 테두리와 그림자를 넣어 밝은 곳에서도 읽히게 한다(글꼴 재질을 복사한 재질 하나를 같이 쓴다).</summary>
    public static void MakeReadable(TMP_Text _text)
    {
        Material _material = AssetDatabase.LoadAssetAtPath<Material>(TEXT_MATERIAL_PATH);
        if (_material == null)
        {
            _material = new Material(_text.font.material);
            AssetDatabase.CreateAsset(_material, TEXT_MATERIAL_PATH);
        }

        _material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
        _material.EnableKeyword(ShaderUtilities.Keyword_Outline);
        _material.SetColor(ShaderUtilities.ID_OutlineColor, DIM_COLOR);
        _material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
        _material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        _material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(DIM_COLOR.r, DIM_COLOR.g, DIM_COLOR.b, 0.85f));
        _material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
        _material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.5f);
        _material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.4f);
        EditorUtility.SetDirty(_material);
        AssetDatabase.SaveAssetIfDirty(_material);

        _text.fontSharedMaterial = _material;
        EditorUtility.SetDirty(_text);
    }

    private static Sprite LoadSprite()
    {
        if (AssetImporter.GetAtPath(KEY_ART_PATH) is TextureImporter _importer && _importer.textureType != TextureImporterType.Sprite)
        {
            _importer.textureType = TextureImporterType.Sprite;
            _importer.spriteImportMode = SpriteImportMode.Single;
            _importer.mipmapEnabled = false;
            _importer.textureCompression = TextureImporterCompression.CompressedHQ;
            _importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(KEY_ART_PATH);
    }
}
