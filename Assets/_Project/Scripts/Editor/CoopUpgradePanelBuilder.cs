using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Upgrade Panel: 협동 강화 카탈로그로 Tab 강화창 프리팹(CoopUpgradePanel)을 만든다.
// 목재 강화를 분류(UpgradeData.Category)별 탭에 카드로 놓는다(카탈로그 순서). 다시 돌리면 프리팹을 새로 만든다. 트리 배치 함수(PlaceNodes 등)는 REROOT 화면 빌더가 쓴다.
// 지금 열린 씬이 CoopScene이면 강화창·TeamUpgradeSync를 씬에 놓고 CoopLifetimeScope에 연결한다(이미 있으면 건너뛴다). 씬 저장은 직접 한다.
public static class CoopUpgradePanelBuilder
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string NODE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeNode.prefab";
    private const string LINE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeLine.prefab";
    private const string PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab";
    private const string SCENE_NAME = "CoopScene";

    private const float COLUMN_SPACING = 230f;
    private const float ROW_SPACING = 190f;
    private static readonly Vector2 NODE_SIZE = new(170f, 150f);
    private const float TREE_PADDING = 40f;
    // 줄여도 글자가 읽히는 최소 비율. 이보다 넓으면 가로로 스크롤한다.
    private const float MIN_TREE_SCALE = 0.7f;
    private static readonly Vector2 REFERENCE_SIZE = new(1920f, 1080f);
    private const int SORTING_ORDER = 20;

    private static readonly Color DIM_COLOR = new(0.02f, 0.03f, 0.02f, 0.82f);
    private static readonly Color CARD_COLOR = new(0.09f, 0.11f, 0.1f, 0.97f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color DIM_TEXT_COLOR = new(0.6f, 0.62f, 0.6f);

    [MenuItem("REROOT/Coop/Build Upgrade Panel")]
    public static void Build()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        GameObject _nodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NODE_PREFAB_PATH);
        GameObject _linePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LINE_PREFAB_PATH);
        if (_catalog == null || _nodePrefab == null || _linePrefab == null)
        {
            Debug.LogError($"[협동 강화창] 카탈로그({CATALOG_PATH}) 또는 노드·선 프리팹을 찾지 못함");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH) != null
            && !EditorUtility.DisplayDialog("협동 강화창", "CoopUpgradePanel 프리팹을 새로 만듭니다. 손으로 고친 배치는 사라집니다.", "만들기", "취소"))
        {
            return;
        }

        Rebuild(_catalog, _nodePrefab, _linePrefab);
    }

    /// <summary>묻지 않고 프리팹을 새로 만든다(메뉴와 에디터 스크립트가 쓴다).</summary>
    public static void Rebuild()
    {
        Rebuild(AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH),
            AssetDatabase.LoadAssetAtPath<GameObject>(NODE_PREFAB_PATH),
            AssetDatabase.LoadAssetAtPath<GameObject>(LINE_PREFAB_PATH));
    }

    private static void Rebuild(UpgradeCatalog _catalog, GameObject _nodePrefab, GameObject _linePrefab)
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[협동 강화창] Cinzel·Nunito 글꼴 에셋을 찾지 못해 만들지 않는다(기본 글꼴은 한글이 안 보인다). 글꼴을 먼저 가져온다.");
            return;
        }

        GameObject _root = CreatePanel(_catalog, _titleFont, _bodyFont);
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[협동 강화창] 프리팹 저장: {PANEL_PREFAB_PATH}");

        InstallInOpenScene(_catalog);
    }

    // 탭 순서와 이름(영어, 번역 표에 한국어), 아이콘 대신 쓰는 탭 색.
    private static readonly (UpgradeCategory category, string label, Color color)[] TABS =
    {
        (UpgradeCategory.Axe, "Axe", new Color(0.85f, 0.45f, 0.35f)),
        (UpgradeCategory.Skill, "Skills", new Color(0.55f, 0.5f, 0.9f)),
        (UpgradeCategory.Carry, "Carry", new Color(0.4f, 0.75f, 0.45f)),
        (UpgradeCategory.Grinder, "Grinder", new Color(0.95f, 0.75f, 0.3f)),
        (UpgradeCategory.Crew, "Crew", new Color(1f, 0.62f, 0.35f)),
        // 씨앗 강화(분류 None)는 보기만 하는 씨앗 탭. 사는 곳은 REROOT 화면.
        (UpgradeCategory.None, "Seeds", new Color(0.5f, 0.85f, 0.55f)),
    };

    // 화면 배치(기준 1920x1080): 왼쪽 칸(상세·REROOT 카드) 폭, 오른쪽 카드 칸이 시작하는 x, 카드 크기
    private const float LEFT_COLUMN_X = 240f;
    private const float LEFT_COLUMN_WIDTH = 400f;
    private const float CARD_AREA_LEFT = 480f;
    private const float TAB_GAP = 16f;
    private const string COIN_ICON_PATH = "Assets/_Project/Art/UI/Icon_01_Coin.png";
    private static readonly Vector2 CARD_SIZE = new(680f, 150f);
    private static readonly Color BADGE_COLOR = new(0.45f, 0.85f, 0.4f);

    private static GameObject CreatePanel(UpgradeCatalog _catalog, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        // 루트: 늘 켜져 있어 Tab을 받는다. 다른 HUD 위에 그리도록 따로 정렬한다.
        GameObject _root = new("CoopUpgradePanel", typeof(RectTransform));
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = SORTING_ORDER;
        _root.AddComponent<GraphicRaycaster>();
        CoopUpgradePanel _panel = _root.AddComponent<CoopUpgradePanel>();

        // 창: 화면 전체를 어둡게 덮어 뒤(게임 화면, 나가기 버튼)를 누르지 못하게 한다.
        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_window.transform);
        _window.AddComponent<Image>().color = DIM_COLOR;
        CanvasGroup _canvasGroup = _window.AddComponent<CanvasGroup>();

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "UPGRADES", _titleFont, 48f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(900f, 70f));
        TMP_Text _forest = EditorUiFactory.CreateText("ForestProgress", _window.transform, "Felled 0%", _bodyFont, 24f, DIM_TEXT_COLOR, false);
        EditorUiFactory.Place(_forest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(900f, 44f));

        // 왼쪽 위 돈 상자: 동전 아이콘 + 큰 금색 숫자(카드 비용과 같은 색), 밑에 팀 씨앗.
        GameObject _moneyBox = EditorUiFactory.CreateChild("MoneyBox", _window.transform);
        EditorUiFactory.Place((RectTransform)_moneyBox.transform, new Vector2(0f, 1f), new Vector2(LEFT_COLUMN_X, -88f), new Vector2(LEFT_COLUMN_WIDTH, 136f));
        _moneyBox.AddComponent<Image>().color = CARD_COLOR;
        GameObject _coinObject = EditorUiFactory.CreateChild("CoinIcon", _moneyBox.transform);
        EditorUiFactory.Place((RectTransform)_coinObject.transform, new Vector2(0f, 1f), new Vector2(62f, -52f), new Vector2(68f, 68f));
        Image _coin = _coinObject.AddComponent<Image>();
        _coin.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(COIN_ICON_PATH);
        _coin.preserveAspect = true;
        _coin.raycastTarget = false;
        TMP_Text _money = CreateCardText("MoneyText", _moneyBox.transform, _bodyFont, 50f, GOLD_COLOR, new Vector2(0f, 1f), new Vector2(255f, -52f), new Vector2(270f, 70f), TextAlignmentOptions.Left);
        _money.text = "0";
        _money.fontStyle = FontStyles.Bold;
        FitOneLine(_money, 28f);
        TMP_Text _teamSeeds = EditorUiFactory.CreateIconText("TeamSeedsText", _moneyBox.transform, AssetDatabase.LoadAssetAtPath<Sprite>(EditorUiFactory.SEED_ICON_PATH), 30f,
            "Seeds 0", _bodyFont, 24f, BADGE_COLOR, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(200f, 26f), 38f);

        TMP_Text _hint = EditorUiFactory.CreateText("Hint", _window.transform, "Tab to close", _bodyFont, 22f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(600f, 34f));

        Button _closeButton = EditorUiFactory.CreateButton("CloseButton", _window.transform, "Close", _bodyFont, 26f, CARD_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_closeButton.transform, new Vector2(1f, 1f), new Vector2(-130f, -60f), new Vector2(180f, 60f));

        Sprite _circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        UpgradeCardGrid _grid = _window.AddComponent<UpgradeCardGrid>();
        List<UpgradeData> _woodUpgrades = Filter(_catalog, UpgradeCurrency.Wood);
        SerializedObject _gridSerialized = new(_grid);
        SerializedProperty _tabs = _gridSerialized.FindProperty("_tabs");
        _tabs.arraySize = TABS.Length;
        for (int i = 0; i < TABS.Length; i++)
        {
            (UpgradeCategory _category, string _label, Color _color) = TABS[i];
            Button _tabButton = EditorUiFactory.CreateButton($"Tab_{_category}", _window.transform, _label, _bodyFont, 28f, CARD_COLOR, TEXT_COLOR, true);
            // 탭이 늘어도 카드 칸 너비(오른쪽 여백 40) 안에 다 들어가게 나눈다.
            float _tabStep = (REFERENCE_SIZE.x - CARD_AREA_LEFT - 40f + TAB_GAP) / TABS.Length;
            float _tabWidth = _tabStep - TAB_GAP;
            EditorUiFactory.Place((RectTransform)_tabButton.transform, new Vector2(0f, 1f), new Vector2(CARD_AREA_LEFT + _tabWidth * 0.5f + i * _tabStep, -175f), new Vector2(_tabWidth, 64f));
            GameObject _badge = EditorUiFactory.CreateChild("Badge", _tabButton.transform);
            EditorUiFactory.Place((RectTransform)_badge.transform, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(38f, 38f));
            Image _badgeImage = _badge.AddComponent<Image>();
            _badgeImage.sprite = _circle;
            _badgeImage.color = BADGE_COLOR;
            _badgeImage.raycastTarget = false;
            TMP_Text _badgeText = EditorUiFactory.CreateText("Count", _badge.transform, "0", _bodyFont, 20f, CARD_COLOR, false);
            EditorUiFactory.Stretch(_badgeText.rectTransform);

            RectTransform _content = CreateCardArea(_window.transform, _category);
            foreach (UpgradeData _upgrade in _category == UpgradeCategory.None ? Filter(_catalog, UpgradeCurrency.Seed) : _woodUpgrades)
            {
                if (_upgrade.Category == _category)
                {
                    CreateCard(_upgrade, _content, _color, _circle, _bodyFont);
                }
            }

            SerializedProperty _tab = _tabs.GetArrayElementAtIndex(i);
            _tab.FindPropertyRelative("Category").enumValueIndex = (int)_category;
            _tab.FindPropertyRelative("Button").objectReferenceValue = _tabButton;
            _tab.FindPropertyRelative("Background").objectReferenceValue = _tabButton.targetGraphic;
            _tab.FindPropertyRelative("Content").objectReferenceValue = _content.parent.gameObject;
            _tab.FindPropertyRelative("Badge").objectReferenceValue = _badge;
            _tab.FindPropertyRelative("BadgeText").objectReferenceValue = _badgeText;
        }

        // 왼쪽 위 상세 칸: 고른 카드의 큰 아이콘·이름·레벨·설명·구매 버튼
        GameObject _detail = EditorUiFactory.CreateChild("Detail", _window.transform);
        EditorUiFactory.Place((RectTransform)_detail.transform, new Vector2(0f, 1f), new Vector2(LEFT_COLUMN_X, -460f), new Vector2(LEFT_COLUMN_WIDTH, 500f));
        _detail.AddComponent<Image>().color = CARD_COLOR;
        GameObject _detailIconObject = EditorUiFactory.CreateChild("Icon", _detail.transform);
        EditorUiFactory.Place((RectTransform)_detailIconObject.transform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(150f, 150f));
        Image _detailIcon = _detailIconObject.AddComponent<Image>();
        _detailIcon.sprite = _circle;
        _detailIcon.preserveAspect = true;
        _detailIcon.raycastTarget = false;
        TMP_Text _detailName = EditorUiFactory.CreateText("Name", _detail.transform, "Name", _bodyFont, 30f, GOLD_COLOR, false);
        EditorUiFactory.Place(_detailName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(370f, 52f));
        FitOneLine(_detailName, 20f);
        TMP_Text _detailLevel = EditorUiFactory.CreateText("Level", _detail.transform, "Lv 0/3", _bodyFont, 22f, DIM_TEXT_COLOR, false);
        EditorUiFactory.Place(_detailLevel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -245f), new Vector2(370f, 36f));
        TMP_Text _detailDescription = EditorUiFactory.CreateText("Description", _detail.transform, "Description", _bodyFont, 24f, TEXT_COLOR, false);
        EditorUiFactory.Place(_detailDescription.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(360f, 110f));
        Button _buyButton = EditorUiFactory.CreateButton("BuyButton", _detail.transform, "Buy", _bodyFont, 28f, GOLD_COLOR, CARD_COLOR, false);
        EditorUiFactory.Place((RectTransform)_buyButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 55f), new Vector2(340f, 66f));
        // 긴 "○○ 구매 시 공개"가 두 줄로 넘치지 않게 한 줄에 줄여 넣는다.
        FitOneLine(_buyButton.GetComponentInChildren<TMP_Text>(), 16f);

        _gridSerialized.FindProperty("_detail").objectReferenceValue = _detail;
        _gridSerialized.FindProperty("_detailIcon").objectReferenceValue = _detailIcon;
        _gridSerialized.FindProperty("_detailName").objectReferenceValue = _detailName;
        _gridSerialized.FindProperty("_detailDescription").objectReferenceValue = _detailDescription;
        _gridSerialized.FindProperty("_detailLevel").objectReferenceValue = _detailLevel;
        _gridSerialized.FindProperty("_buyButton").objectReferenceValue = _buyButton;
        _gridSerialized.FindProperty("_buyText").objectReferenceValue = _buyButton.GetComponentInChildren<TMP_Text>();
        _gridSerialized.ApplyModifiedPropertiesWithoutUndo();

        // REROOT 카드(왼쪽 아래, 상세 칸 밑): 값은 모두에게, 버튼은 호스트에게만.
        GameObject _card = EditorUiFactory.CreateChild("RerootCard", _window.transform);
        EditorUiFactory.Place((RectTransform)_card.transform, new Vector2(0f, 0f), new Vector2(LEFT_COLUMN_X, 210f), new Vector2(LEFT_COLUMN_WIDTH, 250f));
        _card.AddComponent<Image>().color = CARD_COLOR;
        TMP_Text _cardTitle = EditorUiFactory.CreateText("Title", _card.transform, "REBIRTH", _titleFont, 34f, GOLD_COLOR, true);
        EditorUiFactory.Place(_cardTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(360f, 52f));
        TMP_Text _costLabel = EditorUiFactory.CreateText("CostLabel", _card.transform, "Cost", _bodyFont, 20f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_costLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(360f, 28f));
        TMP_Text _costText = EditorUiFactory.CreateText("CostText", _card.transform, "0", _bodyFont, 30f, TEXT_COLOR, false);
        EditorUiFactory.Place(_costText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(360f, 38f));
        TMP_Text _seedsText = EditorUiFactory.CreateIconText("SeedsText", _card.transform, AssetDatabase.LoadAssetAtPath<Sprite>(EditorUiFactory.SEED_ICON_PATH), 28f,
            "+0 seeds", _bodyFont, 24f, GOLD_COLOR, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), 32f);
        Button _rerootButton = EditorUiFactory.CreateButton("RerootButton", _card.transform, "Rebirth", _bodyFont, 26f, GOLD_COLOR, CARD_COLOR, true);
        EditorUiFactory.Place((RectTransform)_rerootButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(240f, 56f));
        TMP_Text _hostOnly = EditorUiFactory.CreateText("HostOnlyNotice", _card.transform, "Only the host can start a rebirth", _bodyFont, 20f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_hostOnly.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(360f, 56f));
        // 마지막 숲(환생 스킬을 다 삼): 비용·버튼 대신 이 안내만 보인다.
        TMP_Text _finalNotice = EditorUiFactory.CreateText("FinalForestNotice", _card.transform, "Final forest: fell all 1,000,000 trees", _bodyFont, 24f, GOLD_COLOR, true);
        EditorUiFactory.Place(_finalNotice.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(370f, 50f));
        FitOneLine(_finalNotice, 16f);
        _finalNotice.gameObject.SetActive(false);

        // 확인 창: 화면 가운데, 맨 위에 그리도록 마지막에 둔다.
        GameObject _confirm = EditorUiFactory.CreateChild("RerootConfirm", _window.transform);
        EditorUiFactory.Stretch((RectTransform)_confirm.transform);
        _confirm.AddComponent<Image>().color = DIM_COLOR;
        GameObject _confirmBox = EditorUiFactory.CreateChild("Box", _confirm.transform);
        EditorUiFactory.Place((RectTransform)_confirmBox.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 260f));
        _confirmBox.AddComponent<Image>().color = CARD_COLOR;
        TMP_Text _confirmText = EditorUiFactory.CreateText("Message", _confirmBox.transform, "Start a rebirth? Gold and upgrades reset.", _bodyFont, 28f, TEXT_COLOR, true);
        EditorUiFactory.Place(_confirmText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(560f, 110f));
        Button _confirmButton = EditorUiFactory.CreateButton("ConfirmButton", _confirmBox.transform, "Rebirth", _bodyFont, 26f, GOLD_COLOR, CARD_COLOR, true);
        EditorUiFactory.Place((RectTransform)_confirmButton.transform, new Vector2(0.5f, 0f), new Vector2(-130f, 55f), new Vector2(220f, 60f));
        Button _confirmCancel = EditorUiFactory.CreateButton("CancelButton", _confirmBox.transform, "Cancel", _bodyFont, 26f, DIM_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_confirmCancel.transform, new Vector2(0.5f, 0f), new Vector2(130f, 55f), new Vector2(220f, 60f));

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_canvasGroup").objectReferenceValue = _canvasGroup;
        _serialized.FindProperty("_moneyText").objectReferenceValue = _money;
        _serialized.FindProperty("_teamSeedsText").objectReferenceValue = _teamSeeds;
        _serialized.FindProperty("_closeButton").objectReferenceValue = _closeButton;
        _serialized.FindProperty("_cards").objectReferenceValue = _grid;
        _serialized.FindProperty("_forestProgressText").objectReferenceValue = _forest;
        _serialized.FindProperty("_rerootCostText").objectReferenceValue = _costText;
        _serialized.FindProperty("_rerootSeedsText").objectReferenceValue = _seedsText;
        _serialized.FindProperty("_rerootButton").objectReferenceValue = _rerootButton;
        _serialized.FindProperty("_hostOnlyNotice").objectReferenceValue = _hostOnly.gameObject;
        _serialized.FindProperty("_finalForestNotice").objectReferenceValue = _finalNotice.gameObject;
        SerializedProperty _details = _serialized.FindProperty("_rerootDetails");
        GameObject[] _detailObjects = { _costLabel.gameObject, _costText.gameObject, _seedsText.transform.parent.gameObject };
        _details.arraySize = _detailObjects.Length;
        for (int i = 0; i < _detailObjects.Length; i++)
        {
            _details.GetArrayElementAtIndex(i).objectReferenceValue = _detailObjects[i];
        }
        _serialized.FindProperty("_confirmDialog").objectReferenceValue = _confirm;
        _serialized.FindProperty("_confirmButton").objectReferenceValue = _confirmButton;
        _serialized.FindProperty("_confirmCancelButton").objectReferenceValue = _confirmCancel;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        _window.SetActive(false);
        return _root;
    }

    // 탭 하나의 카드 칸: 세로 스크롤, 카드 2열 격자. 카드를 놓을 Content를 돌려준다(부모 Viewport를 탭이 켜고 끈다).
    private static RectTransform CreateCardArea(Transform _window, UpgradeCategory _category)
    {
        GameObject _viewport = EditorUiFactory.CreateChild($"Cards_{_category}", _window);
        RectTransform _viewportRect = (RectTransform)_viewport.transform;
        _viewportRect.anchorMin = Vector2.zero;
        _viewportRect.anchorMax = Vector2.one;
        _viewportRect.offsetMin = new Vector2(CARD_AREA_LEFT, 80f);
        _viewportRect.offsetMax = new Vector2(-40f, -220f);
        // 빈 곳에서 휠을 굴려도 스크롤되도록 보이지 않는 이미지를 깐다.
        _viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        _viewport.AddComponent<RectMask2D>();

        GameObject _content = EditorUiFactory.CreateChild("Content", _viewport.transform);
        RectTransform _contentRect = (RectTransform)_content.transform;
        _contentRect.anchorMin = new Vector2(0f, 1f);
        _contentRect.anchorMax = new Vector2(1f, 1f);
        _contentRect.pivot = new Vector2(0.5f, 1f);
        _contentRect.offsetMin = _contentRect.offsetMax = Vector2.zero;
        GridLayoutGroup _layout = _content.AddComponent<GridLayoutGroup>();
        _layout.cellSize = CARD_SIZE;
        _layout.spacing = new Vector2(24f, 20f);
        _layout.padding = new RectOffset(8, 8, 8, 8);
        _layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _layout.constraintCount = 2;
        _content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect _scroll = _viewport.AddComponent<ScrollRect>();
        _scroll.viewport = _viewportRect;
        _scroll.content = _contentRect;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 40f;
        return _contentRect;
    }

    // 카드 하나: 테두리(상태 색) 안에 바탕, 왼쪽 아이콘(없으면 탭 색 동그라미), 이름·레벨·효과·비용, 잠금 덮개.
    private static void CreateCard(UpgradeData _upgrade, Transform _parent, Color _tabColor, Sprite _circle, TMP_FontAsset _bodyFont)
    {
        GameObject _card = EditorUiFactory.CreateChild($"Card_{_upgrade.Id}", _parent);
        Image _border = _card.AddComponent<Image>();
        _border.color = DIM_TEXT_COLOR;
        GameObject _fill = EditorUiFactory.CreateChild("Fill", _card.transform);
        RectTransform _fillRect = (RectTransform)_fill.transform;
        EditorUiFactory.Stretch(_fillRect);
        _fillRect.offsetMin = new Vector2(3f, 3f);
        _fillRect.offsetMax = new Vector2(-3f, -3f);
        Image _fillImage = _fill.AddComponent<Image>();
        _fillImage.color = CARD_COLOR;
        Button _button = _card.AddComponent<Button>();
        _button.targetGraphic = _fillImage;

        GameObject _iconObject = EditorUiFactory.CreateChild("Icon", _card.transform);
        EditorUiFactory.Place((RectTransform)_iconObject.transform, new Vector2(0f, 0.5f), new Vector2(75f, 0f), new Vector2(96f, 96f));
        Image _icon = _iconObject.AddComponent<Image>();
        // 아이콘이 있으면 그 그림, 없으면 탭 색 동그라미
        _icon.sprite = _upgrade.Icon != null ? _upgrade.Icon : _circle;
        _icon.color = _upgrade.Icon != null ? Color.white : _tabColor;
        _icon.preserveAspect = true;
        _icon.raycastTarget = false;

        // 잠금 덮개: 아이콘·바탕만 어둡게(글자는 그 위에 그린다).
        GameObject _lock = EditorUiFactory.CreateChild("Lock", _card.transform);
        EditorUiFactory.Stretch((RectTransform)_lock.transform);
        Image _lockImage = _lock.AddComponent<Image>();
        _lockImage.color = new Color(0.02f, 0.03f, 0.02f, 0.7f);
        _lockImage.raycastTarget = false;

        TMP_Text _name = CreateCardText("Name", _card.transform, _bodyFont, 28f, TEXT_COLOR, new Vector2(0f, 1f), new Vector2(390f, -35f), new Vector2(480f, 54f), TextAlignmentOptions.Left);
        TMP_Text _level = CreateCardText("Level", _card.transform, _bodyFont, 24f, GOLD_COLOR, new Vector2(1f, 1f), new Vector2(-65f, -35f), new Vector2(100f, 36f), TextAlignmentOptions.Right);
        TMP_Text _effect = CreateCardText("Effect", _card.transform, _bodyFont, 21f, DIM_TEXT_COLOR, new Vector2(0f, 0.5f), new Vector2(390f, -4f), new Vector2(480f, 44f), TextAlignmentOptions.Left);
        TMP_Text _cost = CreateCardText("Cost", _card.transform, _bodyFont, 24f, TEXT_COLOR, new Vector2(1f, 0f), new Vector2(-105f, 30f), new Vector2(180f, 44f), TextAlignmentOptions.Right);

        UpgradeCardView _view = _card.AddComponent<UpgradeCardView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_data").objectReferenceValue = _upgrade;
        _serialized.FindProperty("_button").objectReferenceValue = _button;
        _serialized.FindProperty("_border").objectReferenceValue = _border;
        _serialized.FindProperty("_icon").objectReferenceValue = _icon;
        _serialized.FindProperty("_nameText").objectReferenceValue = _name;
        _serialized.FindProperty("_levelText").objectReferenceValue = _level;
        _serialized.FindProperty("_effectText").objectReferenceValue = _effect;
        _serialized.FindProperty("_costText").objectReferenceValue = _cost;
        _serialized.FindProperty("_lock").objectReferenceValue = _lock;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 카드 안 한 줄 글자: 줄바꿈 없이, 넘치면 말줄임(16번). 상자 높이가 한글 줄 높이보다 낮으면 줄 전체가 잘려 안 보이니 넉넉히 둔다.
    private static TMP_Text CreateCardText(string _name, Transform _parent, TMP_FontAsset _font, float _size, Color _color,
        Vector2 _anchor, Vector2 _position, Vector2 _boxSize, TextAlignmentOptions _alignment)
    {
        TMP_Text _text = EditorUiFactory.CreateText(_name, _parent, _name, _font, _size, _color, false);
        EditorUiFactory.Place(_text.rectTransform, _anchor, _position, _boxSize);
        _text.alignment = _alignment;
        _text.textWrappingMode = TextWrappingModes.NoWrap;
        _text.overflowMode = TextOverflowModes.Ellipsis;
        return _text;
    }

    // 한 줄로만 쓰고, 길면 글자를 minSize까지 줄인다. 그래도 넘치면 말줄임.
    private static void FitOneLine(TMP_Text _text, float _minSize)
    {
        _text.textWrappingMode = TextWrappingModes.NoWrap;
        _text.overflowMode = TextOverflowModes.Ellipsis;
        _text.enableAutoSizing = true;
        _text.fontSizeMax = _text.fontSize;
        _text.fontSizeMin = _minSize;
    }

    /// <summary>트리 뷰를 _content에 붙이고 툴팁(창의 마지막 자식, 맨 위에 그림)을 만든다. REROOT 화면 빌더도 쓴다.</summary>
    public static UpgradeTreeView CreateTreeView(GameObject _content, RectTransform _contentRect, GameObject _lineRoot, GameObject _lineTemplate,
        Transform _window, TMP_FontAsset _bodyFont)
    {
        GameObject _tooltip = EditorUiFactory.CreateChild("Tooltip", _window);
        RectTransform _tooltipRect = (RectTransform)_tooltip.transform;
        _tooltipRect.pivot = new Vector2(0.5f, 0f);
        _tooltipRect.sizeDelta = new Vector2(380f, 130f);
        Image _tooltipImage = _tooltip.AddComponent<Image>();
        _tooltipImage.color = CARD_COLOR;
        _tooltipImage.raycastTarget = false;
        TMP_Text _tooltipTitle = EditorUiFactory.CreateText("TooltipTitle", _tooltip.transform, "Name", _bodyFont, 26f, GOLD_COLOR, false);
        EditorUiFactory.Place(_tooltipTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(350f, 34f));
        TMP_Text _tooltipBody = EditorUiFactory.CreateText("TooltipBody", _tooltip.transform, "Description", _bodyFont, 20f, TEXT_COLOR, false);
        EditorUiFactory.Place(_tooltipBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(350f, 76f));
        _tooltipTitle.raycastTarget = false;
        _tooltipBody.raycastTarget = false;

        UpgradeTreeView _tree = _content.AddComponent<UpgradeTreeView>();
        SerializedObject _serialized = new(_tree);
        _serialized.FindProperty("_content").objectReferenceValue = _contentRect;
        _serialized.FindProperty("_lineRoot").objectReferenceValue = _lineRoot.transform;
        _serialized.FindProperty("_linePrefab").objectReferenceValue = _lineTemplate.GetComponent<Image>();
        _serialized.FindProperty("_tooltip").objectReferenceValue = _tooltipRect;
        _serialized.FindProperty("_tooltipTitle").objectReferenceValue = _tooltipTitle;
        _serialized.FindProperty("_tooltipBody").objectReferenceValue = _tooltipBody;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _tree;
    }

    /// <summary>카탈로그에서 한 화폐(돈 = Tab 창, 씨앗 = REROOT 화면)로 사는 강화만 순서대로 고른다.</summary>
    public static List<UpgradeData> Filter(UpgradeCatalog _catalog, UpgradeCurrency _currency)
    {
        List<UpgradeData> _result = new();
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade != null && _upgrade.Currency == _currency)
            {
                _result.Add(_upgrade);
            }
        }

        return _result;
    }

    /// <summary>
    /// 창 안에 트리용 가로 스크롤 칸(가장자리에서 띄운 거리, 기준 해상도 1920x1080)을 만들고 그 안의 Content를 돌려준다.
    /// REROOT 화면 빌더도 쓴다. 노드를 놓은 뒤 FitTree로 크기를 맞춘다.
    /// </summary>
    public static ScrollRect CreateTreeArea(Transform _window, float _left, float _right, float _top, float _bottom, out RectTransform _contentRect)
    {
        GameObject _viewport = EditorUiFactory.CreateChild("TreeViewport", _window);
        RectTransform _viewportRect = (RectTransform)_viewport.transform;
        _viewportRect.anchorMin = Vector2.zero;
        _viewportRect.anchorMax = Vector2.one;
        _viewportRect.offsetMin = new Vector2(_left, _bottom);
        _viewportRect.offsetMax = new Vector2(-_right, -_top);
        // 빈 곳을 끌거나 휠을 굴려도 스크롤되도록 보이지 않는 이미지를 깐다.
        _viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        _viewport.AddComponent<RectMask2D>();

        GameObject _content = EditorUiFactory.CreateChild("Content", _viewport.transform);
        _contentRect = (RectTransform)_content.transform;
        EditorUiFactory.Place(_contentRect, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        ScrollRect _scroll = _viewport.AddComponent<ScrollRect>();
        _scroll.viewport = _viewportRect;
        _scroll.content = _contentRect;
        _scroll.vertical = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        // 감도를 음수로 둔다: 휠을 내리면 트리가 왼쪽으로 가서 오른쪽(다음) 갈래가 보인다.
        _scroll.scrollSensitivity = -60f;
        // 트리 밖(머리말·설명) 위에서 굴린 휠도 트리를 옆으로 움직이게 창에 연결한다.
        _window.gameObject.AddComponent<UpgradeTreeWheelScroll>().Bind(_scroll);
        return _scroll;
    }

    /// <summary>트리를 스크롤 칸에 맞춰 줄이고, 그래도 넓으면 왼쪽 끝부터 보이게 하고 가로 스크롤을 켠다.</summary>
    public static void FitTree(ScrollRect _scroll, RectTransform _contentRect, Vector2 _treeSize)
    {
        Vector2 _viewSize = REFERENCE_SIZE + _scroll.viewport.sizeDelta;
        float _scale = UpgradeTreeFit.Scale(_treeSize, _viewSize, MIN_TREE_SCALE);
        bool _needsScroll = UpgradeTreeFit.NeedsScroll(_treeSize, _viewSize, MIN_TREE_SCALE);

        Vector2 _anchor = new(_needsScroll ? 0f : 0.5f, 0.5f);
        _contentRect.anchorMin = _contentRect.anchorMax = _contentRect.pivot = _anchor;
        _contentRect.anchoredPosition = Vector2.zero;
        _contentRect.sizeDelta = _treeSize;
        _contentRect.localScale = new Vector3(_scale, _scale, 1f);
        _scroll.horizontal = _needsScroll;
    }

    /// <summary>노드를 갈래마다 밑에서 위로 한 칸씩 놓고 트리 크기(여백 포함)를 돌려준다. REROOT 화면 빌더도 쓴다.</summary>
    public static Vector2 PlaceNodes(IReadOnlyList<UpgradeData> _upgrades, GameObject _nodePrefab, Transform _parent)
    {
        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(_upgrades);
        int _columns = 1;
        int _rows = 1;
        foreach (Vector2Int _cell in _cells.Values)
        {
            _columns = Mathf.Max(_columns, _cell.x + 1);
            _rows = Mathf.Max(_rows, _cell.y + 1);
        }

        foreach (UpgradeData _upgrade in _upgrades)
        {
            if (_upgrade == null || !_cells.TryGetValue(_upgrade, out Vector2Int _cell))
            {
                continue;
            }

            GameObject _node = (GameObject)PrefabUtility.InstantiatePrefab(_nodePrefab, _parent);
            _node.name = $"Node_{_upgrade.Id}";
            RectTransform _rect = (RectTransform)_node.transform;
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            // 가운데 정렬. 줄은 위로 갈수록 커지므로 y는 그대로 더한다(밑에서 위로).
            _rect.anchoredPosition = new Vector2(
                (_cell.x - (_columns - 1) * 0.5f) * COLUMN_SPACING,
                (_cell.y - (_rows - 1) * 0.5f) * ROW_SPACING);

            SerializedObject _serialized = new(_node.GetComponent<UpgradeNodeView>());
            _serialized.FindProperty("_data").objectReferenceValue = _upgrade;
            _serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        return new Vector2(
            (_columns - 1) * COLUMN_SPACING + NODE_SIZE.x + TREE_PADDING * 2f,
            (_rows - 1) * ROW_SPACING + NODE_SIZE.y + TREE_PADDING * 2f);
    }

    // 열린 씬이 CoopScene이면 강화창과 TeamUpgradeSync를 놓고 CoopLifetimeScope에 연결한다.
    private static void InstallInOpenScene(UpgradeCatalog _catalog)
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>();
        if (_scene.name != SCENE_NAME || _scope == null)
        {
            Debug.Log($"[협동 강화창] {SCENE_NAME}을 열고 다시 실행하면 씬에도 놓는다.");
            return;
        }

        SerializedObject _scopeSerialized = new(_scope);
        _scopeSerialized.FindProperty("_upgradeCatalog").objectReferenceValue = _catalog;

        SerializedProperty _panelProperty = _scopeSerialized.FindProperty("_upgradePanel");
        if (_panelProperty.objectReferenceValue == null)
        {
            CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
            Canvas _canvas = _hud != null ? _hud.GetComponentInParent<Canvas>(true).rootCanvas : null;
            if (_canvas == null)
            {
                Debug.LogError("[협동 강화창] CoopHud가 든 Canvas를 찾지 못함");
                return;
            }

            GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH);
            GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, _canvas.transform);
            _instance.transform.SetAsLastSibling();
            Undo.RegisterCreatedObjectUndo(_instance, "Install Coop Upgrade Panel");
            _panelProperty.objectReferenceValue = _instance.GetComponent<CoopUpgradePanel>();
        }

        SerializedProperty _syncProperty = _scopeSerialized.FindProperty("_teamUpgradeSync");
        if (_syncProperty.objectReferenceValue == null)
        {
            SerializedProperty _moneySync = _scopeSerialized.FindProperty("_teamMoneySync");
            Transform _parent = _moneySync.objectReferenceValue is Component _money ? _money.transform.parent : null;

            GameObject _syncObject = new("TeamUpgradeSync");
            _syncObject.transform.SetParent(_parent, false);
            // 씬에 놓인 NetworkObject는 NGO 씬 관리가 참가자 쪽 것과 맞춰 준다.
            _syncObject.AddComponent<NetworkObject>();
            TeamUpgradeSync _sync = _syncObject.AddComponent<TeamUpgradeSync>();
            Undo.RegisterCreatedObjectUndo(_syncObject, "Install Team Upgrade Sync");
            _syncProperty.objectReferenceValue = _sync;
        }

        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[협동 강화창] CoopScene에 강화창·TeamUpgradeSync를 놓고 CoopLifetimeScope에 연결했다. 씬을 저장한다.");
    }
}
