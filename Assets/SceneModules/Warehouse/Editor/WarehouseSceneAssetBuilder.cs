#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.SceneModules.Warehouse.Editor
{
public static class WarehouseSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";
    public const string SlotPrefabPath = "Assets/SceneModules/Warehouse/Prefabs/WarehouseItemSlot.prefab";

    private const string ArtRoot = "Assets/SceneModules/Warehouse/Art/UIv04";
    private const string BackgroundPath = ArtRoot + "/warehouse_v04_background.png";
    private const string PanelPath = ArtRoot + "/warehouse_v04_panel.png";
    private const string SlotPath = ArtRoot + "/warehouse_v04_slot.png";
    private const string ReturnPath = ArtRoot + "/button_return.png";
    private const string StoneTabPath = ArtRoot + "/tab_stack.png";
    private const string InProgressTabPath = ArtRoot + "/tab_link.png";
    private const string FinishedTabPath = ArtRoot + "/tab_grid.png";
    private const string OpenTabPath = ArtRoot + "/tab_chest.png";
    private const string ArtCatalogPath =
        "Assets/GameContent/Config/ArtSpriteCatalog.asset";

    [MenuItem("InkStone/Warehouse/Replace With UI v0.4")]
    public static void ReplaceWithUiV04()
    {
        ConfigureArt();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(SlotPrefabPath)!);

        var scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = Object.FindAnyObjectByType<WarehouseSceneRoot>()
            ?? new GameObject("WarehouseSceneRoot").AddComponent<WarehouseSceneRoot>();
        var previousCanvas = GameObject.Find("WarehouseCanvas");
        if (previousCanvas != null)
        {
            if (root.transform.IsChildOf(previousCanvas.transform))
            {
                root.transform.SetParent(null, true);
            }
            Object.DestroyImmediate(previousCanvas);
        }

        var slotPrefab = RebuildSlotPrefab();
        var canvas = AuthorLayout(slotPrefab);
        WireRoot(root, canvas, slotPrefab);
        EnsureEventSystem();
        SceneModuleViewport.EnsureCamera(scene);
        InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene, "Warehouse");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Warehouse UI v0.4 layout replaced and all scene references are wired.");
    }

    public static void ReplaceWithUiV04FromCommandLine() => ReplaceWithUiV04();

    [MenuItem("InkStone/Warehouse/Migrate Centered Image Inventory Layout")]
    public static void MigrateCenteredImageInventoryLayout()
    {
        ConfigureArt();
        if (!File.Exists(ScenePath))
        {
            throw new FileNotFoundException("Warehouse scene does not exist. Run Replace With UI v0.4 first.", ScenePath);
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = Object.FindAnyObjectByType<WarehouseSceneRoot>()
            ?? throw new InvalidOperationException("WarehouseSceneRoot is missing.");
        var canvas = GameObject.Find("WarehouseCanvas")?.GetComponent<Canvas>()
            ?? throw new InvalidOperationException("WarehouseCanvas is missing.");
        var panel = FindRequired<RectTransform>(canvas.transform, "SafeArea/WarehousePanel");
        var slotPrefab = RebuildSlotPrefab();

        DestroyDirectChild(panel, "TitleRule");
        DestroyDirectChild(panel, "SelectedSummary");
        Place(FindRequired<RectTransform>(panel, "Title"), new Vector2(0f, 680f), new Vector2(540f, 76f));
        LayoutCategoryTabs(FindRequired<RectTransform>(panel, "CategoryTabs"));
        LayoutInventory(FindRequired<ScrollRect>(panel, "InventoryViewport"), slotPrefab);
        CreateOrUpdateFeedback(panel);
        Place(FindRequired<RectTransform>(panel, "Footer"), new Vector2(0f, -666f), new Vector2(620f, 120f));

        WireRoot(root, canvas, slotPrefab);
        EnsureEventSystem();
        SceneModuleViewport.EnsureCamera(scene);
        InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Warehouse image-only inventory layout migrated without rebuilding the page.");
    }

    [MenuItem("InkStone/Warehouse/Repair Authored UI References")]
    public static void Build()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        ConfigureArt();
        if (!File.Exists(ScenePath))
        {
            throw new FileNotFoundException("Warehouse scene does not exist. Run Replace With UI v0.4 first.", ScenePath);
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = Object.FindAnyObjectByType<WarehouseSceneRoot>()
            ?? throw new InvalidOperationException("WarehouseSceneRoot is missing.");
        var canvas = GameObject.Find("WarehouseCanvas")?.GetComponent<Canvas>()
            ?? throw new InvalidOperationException("WarehouseCanvas is missing. Run Replace With UI v0.4 first.");
        var prefab = AssetDatabase.LoadAssetAtPath<WarehouseItemSlotView>(SlotPrefabPath)
            ?? throw new InvalidOperationException("Warehouse item slot prefab is missing. Run Replace With UI v0.4 first.");

        WireRoot(root, canvas, prefab);
        EnsureEventSystem();
        SceneModuleViewport.EnsureCamera(scene);
        InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Warehouse UI v0.4 references were repaired without changing authored layout.");
    }

    public static void BuildFromCommandLine() => Build();

    [MenuItem("InkStone/Warehouse/Validate Authored UI")]
    public static void Validate()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        if (!File.Exists(ScenePath))
        {
            throw new FileNotFoundException("Warehouse scene does not exist.", ScenePath);
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = Object.FindAnyObjectByType<WarehouseSceneRoot>()
            ?? throw new InvalidOperationException("WarehouseSceneRoot is missing.");
        var canvas = GameObject.Find("WarehouseCanvas")?.GetComponent<Canvas>()
            ?? throw new InvalidOperationException("WarehouseCanvas is missing.");
        var panel = FindRequired<RectTransform>(canvas.transform, "SafeArea/WarehousePanel");
        if (panel.anchorMin != new Vector2(.5f, .5f) ||
            panel.anchorMax != new Vector2(.5f, .5f) ||
            panel.pivot != new Vector2(.5f, .5f) ||
            panel.anchoredPosition != Vector2.zero)
        {
            throw new InvalidOperationException("WarehousePanel must remain centered in SafeArea.");
        }

        var scroll = FindRequired<ScrollRect>(
            canvas.transform,
            "SafeArea/WarehousePanel/InventoryViewport");
        if (!scroll.vertical || scroll.horizontal)
        {
            throw new InvalidOperationException("Warehouse inventory must only scroll vertically.");
        }

        var grid = scroll.content.GetComponent<GridLayoutGroup>();
        if (grid == null || grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount ||
            grid.constraintCount != 3)
        {
            throw new InvalidOperationException("Warehouse inventory must use a fixed three-column grid.");
        }

        if (scroll.content.GetComponentsInChildren<WarehouseItemSlotView>(true).Length < 12)
        {
            throw new InvalidOperationException("Warehouse scene must contain at least twelve authored slots.");
        }

        var background = FindRequired<Image>(canvas.transform, "WarehouseBackground");
        if (AssetDatabase.GetAssetPath(background.sprite) != BackgroundPath)
        {
            throw new InvalidOperationException("Warehouse must use the UI v0.4 background.");
        }

        if (canvas.transform.Find("BackgroundDimmer") != null)
        {
            throw new InvalidOperationException("Warehouse UI v0.4 must not keep the legacy background dimmer.");
        }

        var serializedRoot = new SerializedObject(root);
        if (serializedRoot.FindProperty("slotViews").arraySize < 12 ||
            serializedRoot.FindProperty("finishedDetailView").objectReferenceValue == null ||
            serializedRoot.FindProperty("feedbackText").objectReferenceValue == null)
        {
            throw new InvalidOperationException("Warehouse root has incomplete authored UI references.");
        }

        if (panel.Find("TitleRule") != null || panel.Find("SelectedSummary") != null)
        {
            throw new InvalidOperationException("Warehouse must not keep the removed title rule or selected summary.");
        }

        var tabs = FindRequired<RectTransform>(panel, "CategoryTabs");
        if (tabs.anchoredPosition.x != 0f || tabs.sizeDelta.x < 760f)
        {
            throw new InvalidOperationException("Warehouse category tabs must be centered horizontally at the top of the panel.");
        }

        if (scroll.viewport.anchoredPosition.x != 0f || scroll.viewport.anchorMin.x != .5f ||
            scroll.viewport.anchorMax.x != .5f)
        {
            throw new InvalidOperationException("Warehouse inventory viewport must share the panel's horizontal center axis.");
        }

        if (scroll.verticalScrollbar == null ||
            scroll.verticalScrollbarVisibility != ScrollRect.ScrollbarVisibility.AutoHide)
        {
            throw new InvalidOperationException("Warehouse inventory requires an auto-hiding vertical scrollbar.");
        }

        if (scroll.content.GetComponentsInChildren<Text>(true).Length != 0)
        {
            throw new InvalidOperationException("Warehouse inventory slots must be image-only.");
        }

        if (!scene.isDirty)
        {
            Debug.Log("Warehouse UI v0.4 validation passed.");
        }
    }

    private static Canvas AuthorLayout(WarehouseItemSlotView slotPrefab)
    {
        var canvas = CreateCanvas();
        var background = CreateImage(
            canvas.transform,
            "WarehouseBackground",
            LoadSprite(BackgroundPath),
            Color.white);
        Stretch(background.rectTransform);
        background.raycastTarget = false;
        background.gameObject.AddComponent<FullscreenCoverImage>();

        var safeArea = new GameObject("SafeArea", typeof(RectTransform), typeof(WarehouseSafeArea));
        safeArea.transform.SetParent(canvas.transform, false);
        Stretch(safeArea.GetComponent<RectTransform>());

        var panel = CreateImage(
            safeArea.transform,
            "WarehousePanel",
            LoadSprite(PanelPath),
            Color.white);
        Place(panel.rectTransform, Vector2.zero, new Vector2(930f, 1600f));
        panel.type = Image.Type.Sliced;
        panel.raycastTarget = false;

        CreateText(
            panel.transform,
            "Title",
            "仓库",
            new Vector2(0f, 680f),
            new Vector2(540f, 76f),
            48,
            FontStyle.Bold);
        CreateCategoryTabs(panel.transform);
        CreateInventory(panel.transform, slotPrefab);
        CreateFooter(panel.transform);
        CreateFinishedDetail(safeArea.transform);
        return canvas;
    }

    private static Canvas CreateCanvas()
    {
        var owner = new GameObject(
            "WarehouseCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var canvas = owner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = owner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .65f;
        return canvas;
    }

    private static void CreateCategoryTabs(Transform panel)
    {
        var tabs = new GameObject("CategoryTabs", typeof(RectTransform));
        tabs.transform.SetParent(panel, false);
        LayoutCategoryTabs(tabs.GetComponent<RectTransform>());

        CreateCategoryButton(
            tabs.transform,
            "Category_Stone",
            "原石\n0 件",
            new Vector2(-270f, 0f),
            LoadSprite(StoneTabPath));
        CreateCategoryButton(
            tabs.transform,
            "Category_InProgressInkstone",
            "在制砚\n0 件",
            Vector2.zero,
            LoadSprite(InProgressTabPath));
        CreateCategoryButton(
            tabs.transform,
            "Category_FinishedInkstone",
            "成品砚\n0 件",
            new Vector2(270f, 0f),
            LoadSprite(FinishedTabPath));
    }

    private static void LayoutCategoryTabs(RectTransform tabs)
    {
        Place(tabs, new Vector2(0f, 560f), new Vector2(820f, 120f));
        var positions = new[] { new Vector2(-270f, 0f), Vector2.zero, new Vector2(270f, 0f) };
        for (var index = 0; index < tabs.childCount && index < positions.Length; index++)
        {
            var child = tabs.GetChild(index).GetComponent<RectTransform>();
            if (child != null)
            {
                Place(child, positions[index], new Vector2(240f, 112f));
                if (child.Find("Label")?.GetComponent<Text>() is Text label)
                {
                    FitCategoryLabel(label);
                }
            }
        }
    }

    private static Button CreateCategoryButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        Sprite sprite)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        owner.transform.SetParent(parent, false);
        Place(owner.GetComponent<RectTransform>(), position, new Vector2(240f, 112f));
        owner.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        var art = CreateImage(owner.transform, "Frame", sprite, new Color(.72f, .66f, .54f, .96f));
        Place(art.rectTransform, new Vector2(-54f, 0f), new Vector2(124f, 70f));
        art.preserveAspect = true;
        art.raycastTarget = false;
        var text = CreateText(owner.transform, "Label", label, new Vector2(66f, 0f), new Vector2(126f, 80f), 20, FontStyle.Bold);
        text.color = new Color(.17f, .11f, .07f, 1f);
        var button = owner.GetComponent<Button>();
        button.targetGraphic = art;
        return button;
    }

    private static void FitCategoryLabel(Text label)
    {
        label.fontSize = Mathf.Min(30, label.fontSize);
        if (label.TryGetComponent<InkStone.Shared.UI.UiTextStyle>(out var style))
        {
            style.SetMaximumFontSize(30);
        }
    }

    private static void CreateInventory(Transform panel, WarehouseItemSlotView slotPrefab)
    {
        var viewport = CreateImage(
            panel,
            "InventoryViewport",
            null,
            new Color(.21f, .15f, .09f, .20f));
        Place(viewport.rectTransform, new Vector2(0f, -20f), new Vector2(800f, 940f));
        // Mask samples this Image's alpha even when its graphic is hidden.
        viewport.color = Color.white;
        var mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = .135f;
        scroll.scrollSensitivity = 40f;

        var content = new GameObject(
            "Content",
            typeof(RectTransform),
            typeof(GridLayoutGroup),
            typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        ConfigureInventoryContent(contentRect);
        scroll.viewport = viewport.rectTransform;
        scroll.content = contentRect;
        scroll.verticalScrollbar = CreateVerticalScrollbar(panel).GetComponent<Scrollbar>();
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.verticalScrollbarSpacing = 10f;

        for (var index = 0; index < 12; index++)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(slotPrefab.gameObject);
            instance.name = $"WarehouseItemSlot_{index + 1:00}";
            instance.transform.SetParent(content.transform, false);
        }
    }

    private static void LayoutInventory(ScrollRect scroll, WarehouseItemSlotView slotPrefab)
    {
        var viewport = scroll.viewport;
        Place(viewport, new Vector2(0f, -20f), new Vector2(800f, 940f));
        var viewportImage = viewport.GetComponent<Image>();
        if (viewportImage == null)
        {
            viewportImage = viewport.gameObject.AddComponent<Image>();
        }

        viewportImage.color = Color.white;
        var mask = viewport.GetComponent<Mask>() ?? viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = .135f;
        scroll.scrollSensitivity = 40f;

        var content = scroll.content
            ?? throw new InvalidOperationException("Warehouse inventory content is missing.");
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        ConfigureInventoryContent(content);

        foreach (var slot in content.GetComponentsInChildren<WarehouseItemSlotView>(true))
        {
            Object.DestroyImmediate(slot.gameObject);
        }

        for (var index = 0; index < 12; index++)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(slotPrefab.gameObject);
            instance.name = $"WarehouseItemSlot_{index + 1:00}";
            instance.transform.SetParent(content, false);
        }

        var panel = scroll.transform.parent
            ?? throw new InvalidOperationException("Warehouse inventory must be inside WarehousePanel.");
        scroll.verticalScrollbar = CreateVerticalScrollbar(panel).GetComponent<Scrollbar>();
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.verticalScrollbarSpacing = 10f;
    }

    private static void ConfigureInventoryContent(RectTransform content)
    {
        var grid = content.GetComponent<GridLayoutGroup>() ?? content.gameObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.cellSize = new Vector2(230f, 210f);
        grid.spacing = new Vector2(16f, 14f);
        grid.padding = new RectOffset(18, 18, 20, 20);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;

        var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static GameObject CreateVerticalScrollbar(Transform panel)
    {
        DestroyDirectChild(panel, "InventoryScrollbar");
        var owner = new GameObject(
            "InventoryScrollbar",
            typeof(RectTransform),
            typeof(Image),
            typeof(Scrollbar));
        owner.transform.SetParent(panel, false);
        var track = owner.GetComponent<Image>();
        track.color = new Color(.26f, .17f, .11f, .36f);
        track.raycastTarget = true;
        Place(track.rectTransform, new Vector2(420f, -20f), new Vector2(16f, 940f));

        var slidingArea = new GameObject("SlidingArea", typeof(RectTransform));
        slidingArea.transform.SetParent(owner.transform, false);
        var slidingRect = slidingArea.GetComponent<RectTransform>();
        Stretch(slidingRect);
        slidingRect.offsetMin = new Vector2(2f, 8f);
        slidingRect.offsetMax = new Vector2(-2f, -8f);

        var handle = CreateImage(
            slidingArea.transform,
            "Handle",
            null,
            new Color(.78f, .60f, .28f, .94f));
        Stretch(handle.rectTransform);
        handle.raycastTarget = true;

        var scrollbar = owner.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handle;
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.size = .25f;
        return owner;
    }

    private static void CreateOrUpdateFeedback(Transform panel)
    {
        var feedbackTransform = panel.Find("FeedbackText");
        var feedback = feedbackTransform == null
            ? CreateText(panel, "FeedbackText", string.Empty, new Vector2(0f, -540f), new Vector2(760f, 50f), 23, FontStyle.Normal)
            : feedbackTransform.GetComponent<Text>()
                ?? throw new InvalidOperationException("Warehouse feedback object must use Text.");
        Place(feedback.rectTransform, new Vector2(0f, -540f), new Vector2(760f, 50f));
        feedback.color = new Color(.25f, .16f, .10f, .96f);
        feedback.raycastTarget = false;
    }

    private static void DestroyDirectChild(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null && child.parent == parent)
        {
            Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void CreateFooter(Transform panel)
    {
        var feedback = CreateText(
            panel,
            "FeedbackText",
            string.Empty,
            new Vector2(0f, -540f),
            new Vector2(760f, 50f),
            23,
            FontStyle.Normal);
        feedback.color = new Color(.25f, .16f, .10f, .96f);

        var footer = new GameObject("Footer", typeof(RectTransform));
        footer.transform.SetParent(panel, false);
        Place(footer.GetComponent<RectTransform>(), new Vector2(0f, -666f), new Vector2(620f, 120f));
        CreateActionButton(footer.transform, "ReturnButton", "返回", new Vector2(-165f, 0f), LoadSprite(ReturnPath));
        CreateActionButton(footer.transform, "OpenButton", "打开", new Vector2(165f, 0f), LoadSprite(OpenTabPath));
    }

    private static Button CreateActionButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        Sprite sprite)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        owner.transform.SetParent(parent, false);
        Place(owner.GetComponent<RectTransform>(), position, new Vector2(280f, 104f));
        owner.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        var art = CreateImage(owner.transform, "Frame", sprite, Color.white);
        Stretch(art.rectTransform);
        art.preserveAspect = true;
        art.raycastTarget = false;
        var text = CreateText(owner.transform, "Label", label, new Vector2(46f, 0f), new Vector2(138f, 62f), 28, FontStyle.Bold);
        text.color = new Color(.15f, .10f, .065f, 1f);
        var button = owner.GetComponent<Button>();
        button.targetGraphic = art;
        return button;
    }

    private static void CreateFinishedDetail(Transform safeArea)
    {
        var overlayImage = CreateImage(
            safeArea,
            "FinishedDetailOverlay",
            null,
            new Color(.035f, .02f, .01f, .78f));
        Stretch(overlayImage.rectTransform);

        var detailPanel = CreateImage(
            overlayImage.transform,
            "DetailPanel",
            LoadSprite(PanelPath),
            Color.white);
        Place(detailPanel.rectTransform, Vector2.zero, new Vector2(830f, 1290f));
        detailPanel.type = Image.Type.Sliced;

        var title = CreateText(
            detailPanel.transform,
            "NameText",
            "成品砚",
            new Vector2(0f, 545f),
            new Vector2(610f, 66f),
            42,
            FontStyle.Bold);
        var visual = CreateImage(detailPanel.transform, "ItemImage", null, Color.white);
        Place(visual.rectTransform, new Vector2(0f, 325f), new Vector2(420f, 300f));
        visual.preserveAspect = true;
        visual.raycastTarget = false;

        var material = CreateText(
            detailPanel.transform,
            "MaterialText",
            "石材：--",
            new Vector2(0f, 128f),
            new Vector2(630f, 52f),
            24,
            FontStyle.Normal);
        var design = CreateText(
            detailPanel.transform,
            "DesignText",
            "纹样：--",
            new Vector2(0f, 66f),
            new Vector2(630f, 52f),
            24,
            FontStyle.Normal);
        var scores = CreateText(
            detailPanel.transform,
            "ScoreText",
            "设计 --    雕刻 --\n打磨 --    上蜡 --",
            new Vector2(0f, -76f),
            new Vector2(630f, 120f),
            25,
            FontStyle.Bold);
        scores.lineSpacing = 1.35f;
        var result = CreateText(
            detailPanel.transform,
            "ResultText",
            "最终评价：--\n总分：--/100    价值：--",
            new Vector2(0f, -226f),
            new Vector2(630f, 120f),
            25,
            FontStyle.Bold);
        result.lineSpacing = 1.35f;

        var sale = CreateActionButton(
            detailPanel.transform,
            "SaleButton",
            "出售  0 铜钱",
            new Vector2(0f, -394f),
            LoadSprite(OpenTabPath));
        var saleLabel = sale.GetComponentInChildren<Text>(true);

        var close = CreateActionButton(
            detailPanel.transform,
            "CloseButton",
            "关闭",
            new Vector2(0f, -516f),
            LoadSprite(ReturnPath));

        var view = overlayImage.gameObject.AddComponent<WarehouseFinishedDetailView>();
        var serialized = new SerializedObject(view);
        Set(serialized, "overlay", overlayImage.gameObject);
        Set(serialized, "itemImage", visual);
        Set(serialized, "nameText", title);
        Set(serialized, "materialText", material);
        Set(serialized, "designText", design);
        Set(serialized, "scoreText", scores);
        Set(serialized, "resultText", result);
        Set(serialized, "saleButtonText", saleLabel);
        Set(serialized, "saleButton", sale);
        Set(serialized, "closeButton", close);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        overlayImage.gameObject.SetActive(false);
    }

    private static WarehouseItemSlotView RebuildSlotPrefab()
    {
        var slotSprite = LoadSprite(SlotPath);
        var owner = new GameObject(
            "WarehouseItemSlot",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(WarehouseItemSlotView));
        Place(owner.GetComponent<RectTransform>(), Vector2.zero, new Vector2(230f, 210f));
        var frame = owner.GetComponent<Image>();
        frame.sprite = slotSprite;
        frame.type = Image.Type.Sliced;
        frame.color = new Color(1f, 1f, 1f, .52f);
        var button = owner.GetComponent<Button>();
        button.targetGraphic = frame;
        button.interactable = false;

        var visual = CreateImage(owner.transform, "ItemImage", null, Color.white);
        Place(visual.rectTransform, Vector2.zero, new Vector2(184f, 158f));
        visual.preserveAspect = true;
        visual.raycastTarget = false;
        visual.gameObject.SetActive(false);

        var selection = CreateImage(
            owner.transform,
            "Selection",
            slotSprite,
            new Color(1f, .72f, .22f, .65f));
        Stretch(selection.rectTransform);
        selection.type = Image.Type.Sliced;
        selection.fillCenter = false;
        selection.raycastTarget = false;
        selection.gameObject.SetActive(false);

        var view = owner.GetComponent<WarehouseItemSlotView>();
        var serialized = new SerializedObject(view);
        Set(serialized, "frameImage", frame);
        Set(serialized, "itemImage", visual);
        Set(serialized, "selectionImage", selection);
        Set(serialized, "selectButton", button);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(owner, SlotPrefabPath)
            .GetComponent<WarehouseItemSlotView>();
        Object.DestroyImmediate(owner);
        return prefab;
    }

    private static void WireRoot(
        WarehouseSceneRoot root,
        Canvas canvas,
        WarehouseItemSlotView slotPrefab)
    {
        var tabs = FindRequired<RectTransform>(
            canvas.transform,
            "SafeArea/WarehousePanel/CategoryTabs");
        var scroll = FindRequired<ScrollRect>(
            canvas.transform,
            "SafeArea/WarehousePanel/InventoryViewport");
        var feedback = FindRequired<Text>(
            canvas.transform,
            "SafeArea/WarehousePanel/FeedbackText");
        var footer = FindRequired<RectTransform>(
            canvas.transform,
            "SafeArea/WarehousePanel/Footer");
        var detail = FindRequired<WarehouseFinishedDetailView>(
            canvas.transform,
            "SafeArea/FinishedDetailOverlay");

        var buttons = new[]
        {
            FindRequired<Button>(tabs, "Category_Stone"),
            FindRequired<Button>(tabs, "Category_InProgressInkstone"),
            FindRequired<Button>(tabs, "Category_FinishedInkstone")
        };
        var labels = buttons.Select(button => button.GetComponentInChildren<Text>(true)).ToArray();
        var slots = scroll.content
            .GetComponentsInChildren<WarehouseItemSlotView>(true)
            .OrderBy(slot => slot.transform.GetSiblingIndex())
            .ToArray();

        var serialized = new SerializedObject(root);
        Set(serialized, "warehouseCanvas", canvas);
        Set(serialized, "inventoryScrollRect", scroll);
        Set(serialized, "inventoryContent", scroll.content);
        Set(serialized, "slotPrefab", slotPrefab);
        SetArray(serialized.FindProperty("slotViews"), slots.Cast<Object>().ToArray());
        SetArray(serialized.FindProperty("categoryButtons"), buttons.Cast<Object>().ToArray());
        SetArray(serialized.FindProperty("categoryLabels"), labels.Cast<Object>().ToArray());
        Set(serialized, "feedbackText", feedback);
        Set(serialized, "returnButton", FindRequired<Button>(footer, "ReturnButton"));
        Set(serialized, "openButton", FindRequired<Button>(footer, "OpenButton"));
        Set(serialized, "finishedDetailView", detail);
        Set(serialized, "artCatalog", AssetDatabase.LoadAssetAtPath<Object>(ArtCatalogPath));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(root);
    }

    private static T FindRequired<T>(Transform parent, string path) where T : Component
    {
        var child = parent.Find(path)
            ?? throw new InvalidOperationException($"Warehouse authored UI is missing '{path}'.");
        return child.GetComponent<T>()
            ?? throw new InvalidOperationException($"Warehouse authored UI '{path}' is missing {typeof(T).Name}.");
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        var eventSystem = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private static void ConfigureArt()
    {
        ConfigureSprite(BackgroundPath, 2048, Vector4.zero);
        ConfigureSprite(PanelPath, 2048, new Vector4(105f, 105f, 105f, 105f));
        ConfigureSprite(SlotPath, 1024, new Vector4(58f, 58f, 58f, 58f));
        ConfigureSprite(ReturnPath, 1024, new Vector4(40f, 40f, 40f, 40f));
        ConfigureSprite(StoneTabPath, 1024, new Vector4(38f, 38f, 38f, 38f));
        ConfigureSprite(InProgressTabPath, 1024, new Vector4(38f, 38f, 38f, 38f));
        ConfigureSprite(FinishedTabPath, 1024, new Vector4(38f, 38f, 38f, 38f));
        ConfigureSprite(OpenTabPath, 1024, new Vector4(38f, 38f, 38f, 38f));
    }

    private static void ConfigureSprite(string path, int maxTextureSize, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        var dirty = importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    !importer.alphaIsTransparency ||
                    importer.mipmapEnabled ||
                    importer.maxTextureSize != maxTextureSize ||
                    importer.spriteBorder != border;
        if (!dirty)
        {
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maxTextureSize;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static Sprite LoadSprite(string path) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(path)
        ?? throw new FileNotFoundException($"Warehouse sprite is missing: {path}", path);

    private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Image));
        owner.transform.SetParent(parent, false);
        var image = owner.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static Text CreateText(
        Transform parent,
        string name,
        string value,
        Vector2 position,
        Vector2 size,
        int fontSize,
        FontStyle style)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Text));
        owner.transform.SetParent(parent, false);
        Place(owner.GetComponent<RectTransform>(), position, size);
        var text = owner.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.color = new Color(.18f, .13f, .09f);
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Set(SerializedObject source, string property, Object value)
    {
        source.FindProperty(property).objectReferenceValue = value;
    }

    private static void SetArray(SerializedProperty property, IReadOnlyList<Object> values)
    {
        property.arraySize = values.Count;
        for (var index = 0; index < values.Count; index++)
        {
            property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }
    }

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
}
#endif
