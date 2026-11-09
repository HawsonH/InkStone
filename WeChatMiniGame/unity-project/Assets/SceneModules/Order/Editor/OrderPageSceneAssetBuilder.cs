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

namespace InkStone.SceneModules.Order.Editor
{
public static class OrderPageSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";
    public const string PrefabPath = "Assets/SceneModules/Order/Prefabs/OrderCard.prefab";
    private const string V04ArtRoot = "Assets/SceneModules/Order/Art/UIv04";
    private const string BackgroundPath = V04ArtRoot + "/order_v04_background.png";
    private const string CardPath = V04ArtRoot + "/order_card.png";
    private const string SubmitPath = V04ArtRoot + "/button_submit.png";
    private const string RecordsPath = V04ArtRoot + "/button_records.png";
    private const string ReturnPath = V04ArtRoot + "/button_return.png";

    [MenuItem("InkStone/Order/Replace With UI v0.4")]
    public static void ReplaceWithUiV04()
    {
        ConfigureArt();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        var scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = UnityEngine.Object.FindAnyObjectByType<OrderPageSceneRoot>()
            ?? new GameObject("OrderPageSceneRoot").AddComponent<OrderPageSceneRoot>();
        RemovePreviousCanvas(root.transform);
        var cardPrefab = BuildCardPrefab();
        var canvas = CreateCanvas();
        var background = CreateImage(canvas.transform, "Background", LoadSprite(BackgroundPath));
        Stretch(background.rectTransform);
        background.gameObject.AddComponent<FullscreenCoverImage>();

        var safeArea = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect));
        safeArea.transform.SetParent(canvas.transform, false);
        Stretch(safeArea.GetComponent<RectTransform>());

        CreateText(safeArea.transform, "PageTitle", "订单", new Vector2(0f, 790f), new Vector2(720f, 72f), 46, FontStyle.Bold);
        var feedback = CreateText(safeArea.transform, "FeedbackText", string.Empty, new Vector2(0f, 722f), new Vector2(860f, 52f), 22, FontStyle.Bold);
        var empty = CreateText(safeArea.transform, "EmptyText", "当前没有可提交的订单。", new Vector2(0f, 30f), new Vector2(720f, 90f), 28, FontStyle.Bold);

        var scroll = CreateOrdersScroll(safeArea.transform, out var content);
        var cards = new List<OrderCardView>();
        for (var index = 0; index < 3; index++)
        {
            var card = PrefabUtility.InstantiatePrefab(cardPrefab, content) as GameObject;
            card.name = $"OrderCard_{index + 1:00}";
            cards.Add(card.GetComponent<OrderCardView>());
        }

        var recordsButton = CreateButton(safeArea.transform, "RecordsButton", "交付记录",
            LoadSprite(RecordsPath), new Vector2(-250f, -800f), new Vector2(320f, 98f));
        var returnButton = CreateButton(safeArea.transform, "ReturnButton", "返回",
            LoadSprite(ReturnPath), new Vector2(250f, -800f), new Vector2(320f, 98f));
        var recordsLayer = CreateRecordsLayer(safeArea.transform, out var recordsCloseButton, out var recordRows);

        var serialized = new SerializedObject(root);
        Set(serialized, "orderCanvas", canvas);
        Set(serialized, "ordersScrollRect", scroll);
        Set(serialized, "ordersContent", content);
        Set(serialized, "orderCardPrefab", cardPrefab.GetComponent<OrderCardView>());
        SetArray(serialized, "orderCards", cards.Cast<Object>().ToArray());
        Set(serialized, "feedbackText", feedback);
        Set(serialized, "emptyText", empty);
        Set(serialized, "recordsButton", recordsButton);
        Set(serialized, "returnButton", returnButton);
        Set(serialized, "recordsLayer", recordsLayer);
        Set(serialized, "recordsCloseButton", recordsCloseButton);
        SetArray(serialized, "recordRows", recordRows.Cast<Object>().ToArray());
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EnsureEventSystem();
        SceneModuleViewport.EnsureCamera(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Order UI v0.4 layout replaced and scene references are wired.");
    }

    public static void ReplaceWithUiV04FromCommandLine() => ReplaceWithUiV04();

    [MenuItem("InkStone/Order/Repair Authored UI References")]
    public static void Build()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        ConfigureArt();
        if (!File.Exists(ScenePath))
        {
            throw new FileNotFoundException(
                "Order scene does not exist. Run Replace With UI v0.4 first.",
                ScenePath);
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindAnyObjectByType<OrderPageSceneRoot>()
            ?? throw new InvalidOperationException("OrderPageSceneRoot is missing.");
        var canvas = GameObject.Find("OrderCanvas")?.GetComponent<Canvas>()
            ?? throw new InvalidOperationException(
                "OrderCanvas is missing. Run Replace With UI v0.4 first.");
        WireRoot(root, canvas);
        EnsureEventSystem();
        SceneModuleViewport.EnsureCamera(scene);
        SceneModuleViewport.EnsureCover(scene, "Background");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Order UI v0.4 references were repaired without changing authored layout.");
    }

    public static void BuildFromCommandLine() => Build();

    [MenuItem("InkStone/Order/Validate Authored UI")]
    public static void Validate()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindAnyObjectByType<OrderPageSceneRoot>()
            ?? throw new InvalidOperationException("OrderPageSceneRoot is missing.");
        var canvas = GameObject.Find("OrderCanvas")?.GetComponent<Canvas>()
            ?? throw new InvalidOperationException("OrderCanvas is missing.");
        var safeArea = Require(canvas.transform, "SafeArea");
        var scroll = Require(safeArea, "OrdersViewport").GetComponent<ScrollRect>();
        var cards = scroll.content.GetComponentsInChildren<OrderCardView>(true);

        if (scroll.horizontal || !scroll.vertical || cards.Length < 3)
        {
            throw new InvalidOperationException("Order UI requires three authored vertical order cards.");
        }

        if (canvas.GetComponentsInChildren<Transform>(true)
            .Any(item => item.name is "BackgroundDimmer" or "OrderPanel" or "PageSubtitle" or "AcceptedOrders"))
        {
            throw new InvalidOperationException("Order UI contains legacy accepted-order layout.");
        }

        AssertSprite(Require(canvas.transform, "Background").GetComponent<Image>(), BackgroundPath);
        AssertSprite(Require(safeArea, "OrdersViewport/Content/OrderCard_01").GetComponent<Image>(), CardPath);
        AssertSprite(Require(safeArea, "RecordsButton").GetComponent<Image>(), RecordsPath);
        AssertSprite(Require(safeArea, "ReturnButton").GetComponent<Image>(), ReturnPath);
        AssertSprite(
            Require(safeArea, "OrdersViewport/Content/OrderCard_01/SubmitButton").GetComponent<Image>(),
            SubmitPath);

        if (root.gameObject.scene != scene)
        {
            throw new InvalidOperationException("OrderPageSceneRoot must belong to the Order scene.");
        }

        Debug.Log("Order UI v0.4 validation passed.");
    }

    private static void ConfigureArt()
    {
        ConfigureSprite(BackgroundPath, 4096, Vector4.zero);
        ConfigureSprite(CardPath, 2048, new Vector4(72f, 72f, 72f, 72f));
        ConfigureSprite(SubmitPath, 1024, new Vector4(40f, 40f, 40f, 40f));
        ConfigureSprite(RecordsPath, 1024, new Vector4(40f, 40f, 40f, 40f));
        ConfigureSprite(ReturnPath, 1024, new Vector4(40f, 40f, 40f, 40f));
    }

    private static GameObject BuildCardPrefab()
    {
        var source = new GameObject("OrderCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(OrderCardView));
        var rect = source.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(880f, 360f);
        var image = source.GetComponent<Image>();
        var normalCard = LoadSprite(CardPath);
        image.sprite = normalCard;
        image.type = Image.Type.Sliced;
        var layout = source.GetComponent<LayoutElement>();
        layout.preferredHeight = 360f;
        layout.minHeight = 360f;

        var title = CreateText(source.transform, "Title", "订单标题", new Vector2(-38f, 112f), new Vector2(560f, 42f), 30, FontStyle.Bold, TextAnchor.MiddleLeft);
        var description = CreateText(source.transform, "Description", "订单说明", new Vector2(-38f, 66f), new Vector2(560f, 40f), 20, FontStyle.Normal, TextAnchor.MiddleLeft);
        var requirement = CreateText(source.transform, "Requirement", "要求", new Vector2(-48f, -10f), new Vector2(590f, 96f), 21, FontStyle.Bold, TextAnchor.UpperLeft);
        var reward = CreateText(source.transform, "Reward", "奖励", new Vector2(-265f, -116f), new Vector2(250f, 64f), 20, FontStyle.Bold, TextAnchor.MiddleLeft);
        var availability = CreateText(source.transform, "Availability", "暂无符合要求的成品", new Vector2(90f, -116f), new Vector2(420f, 70f), 17, FontStyle.Bold, TextAnchor.MiddleLeft);
        var submit = CreateButton(source.transform, "SubmitButton", "提交",
            LoadSprite(SubmitPath), new Vector2(310f, 8f), new Vector2(176f, 92f));

        var serialized = new SerializedObject(source.GetComponent<OrderCardView>());
        Set(serialized, "cardBackground", image);
        Set(serialized, "normalCardSprite", normalCard);
        Set(serialized, "availableCardSprite", normalCard);
        Set(serialized, "unavailableCardSprite", normalCard);
        Set(serialized, "titleText", title);
        Set(serialized, "descriptionText", description);
        Set(serialized, "requirementText", requirement);
        Set(serialized, "rewardText", reward);
        Set(serialized, "availabilityText", availability);
        Set(serialized, "submitButton", submit);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(source, PrefabPath);
        Object.DestroyImmediate(source);
        return prefab;
    }

    private static Canvas CreateCanvas()
    {
        var owner = new GameObject("OrderCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = owner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = owner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = .65f;
        return canvas;
    }

    private static ScrollRect CreateOrdersScroll(Transform parent, out RectTransform content)
    {
        var viewport = new GameObject("OrdersViewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewport.transform.SetParent(parent, false);
        Place(viewport.GetComponent<RectTransform>(), new Vector2(0f, -28f), new Vector2(940f, 1240f));
        viewport.GetComponent<Image>().color = Color.clear;
        var contentOwner = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentOwner.transform.SetParent(viewport.transform, false);
        content = contentOwner.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(.5f, 1f);
        content.offsetMin = new Vector2(0f, 0f);
        content.offsetMax = Vector2.zero;
        var layout = contentOwner.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 20f;
        layout.padding = new RectOffset(0, 0, 14, 14);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        contentOwner.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = viewport.GetComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36f;
        return scroll;
    }

    private static CanvasGroup CreateRecordsLayer(Transform parent, out Button closeButton, out Text[] rows)
    {
        var layer = new GameObject("RecordsOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        layer.transform.SetParent(parent, false);
        Stretch(layer.GetComponent<RectTransform>());
        layer.GetComponent<Image>().color = new Color(0f, 0f, 0f, .56f);
        var panel = CreateImage(layer.transform, "RecordsPanel", LoadSprite(CardPath));
        Place(panel.rectTransform, Vector2.zero, new Vector2(880f, 1320f));
        panel.type = Image.Type.Sliced;
        CreateText(panel.transform, "Title", "交付记录", new Vector2(20f, 540f), new Vector2(640f, 70f), 40, FontStyle.Bold);
        rows = new Text[5];
        for (var index = 0; index < rows.Length; index++)
        {
            rows[index] = CreateText(panel.transform, $"Record_{index + 1:00}", string.Empty,
                new Vector2(18f, 382f - index * 184f), new Vector2(700f, 144f), 21, FontStyle.Normal, TextAnchor.MiddleLeft);
        }
        closeButton = CreateButton(panel.transform, "CloseButton", "关闭",
            LoadSprite(ReturnPath), new Vector2(0f, -548f), new Vector2(320f, 94f));
        return layer.GetComponent<CanvasGroup>();
    }

    private static void RemovePreviousCanvas(Transform root)
    {
        var canvas = GameObject.Find("OrderCanvas");
        if (canvas == null)
        {
            return;
        }

        if (root.IsChildOf(canvas.transform))
        {
            root.SetParent(null, true);
        }

        Object.DestroyImmediate(canvas);
    }

    private static void WireRoot(OrderPageSceneRoot root, Canvas canvas)
    {
        var safeArea = Require(canvas.transform, "SafeArea");
        var scroll = Require(safeArea, "OrdersViewport").GetComponent<ScrollRect>();
        var cards = scroll.content.GetComponentsInChildren<OrderCardView>(true);
        var recordsLayer = Require(safeArea, "RecordsOverlay").GetComponent<CanvasGroup>();
        var serialized = new SerializedObject(root);
        Set(serialized, "orderCanvas", canvas);
        Set(serialized, "ordersScrollRect", scroll);
        Set(serialized, "ordersContent", scroll.content);
        Set(serialized, "orderCardPrefab", AssetDatabase.LoadAssetAtPath<OrderCardView>(PrefabPath));
        SetArray(serialized, "orderCards", cards.Cast<Object>().ToArray());
        Set(serialized, "feedbackText", Require(safeArea, "FeedbackText").GetComponent<Text>());
        Set(serialized, "emptyText", Require(safeArea, "EmptyText").GetComponent<Text>());
        Set(serialized, "recordsButton", Require(safeArea, "RecordsButton").GetComponent<Button>());
        Set(serialized, "returnButton", Require(safeArea, "ReturnButton").GetComponent<Button>());
        Set(serialized, "recordsLayer", recordsLayer);
        Set(serialized, "recordsCloseButton", Require(recordsLayer.transform, "RecordsPanel/CloseButton").GetComponent<Button>());
        SetArray(
            serialized,
            "recordRows",
            recordsLayer.GetComponentsInChildren<Text>(true)
                .Where(text => text.name.StartsWith("Record_"))
                .Cast<Object>()
                .ToArray());
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(root);
    }

    private static Transform Require(Transform parent, string path) =>
        parent.Find(path)
        ?? throw new InvalidOperationException($"Order UI v0.4 is missing '{path}'.");

    private static void AssertSprite(Image image, string path)
    {
        if (image == null || AssetDatabase.GetAssetPath(image.sprite) != path)
        {
            throw new InvalidOperationException($"Order UI must use '{path}'.");
        }
    }

    private static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        var owner = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        owner.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private static void ConfigureSprite(string path, int maxTextureSize, Vector4 border)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
        {
            throw new InvalidOperationException($"No TextureImporter is available at '{path}'.");
        }

        var changed = importer.textureType != TextureImporterType.Sprite ||
                      importer.spriteImportMode != SpriteImportMode.Single ||
                      !importer.alphaIsTransparency ||
                      importer.mipmapEnabled ||
                      importer.wrapMode != TextureWrapMode.Clamp ||
                      importer.maxTextureSize != maxTextureSize ||
                      importer.spriteBorder != border;
        if (!changed)
        {
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = maxTextureSize;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static Image CreateImage(Transform parent, string name, Sprite sprite)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        owner.transform.SetParent(parent, false);
        var image = owner.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        return image;
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        owner.transform.SetParent(parent, false);
        Place(owner.GetComponent<RectTransform>(), position, size);
        var text = owner.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = new Color(.18f, .13f, .09f, 1f);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Sprite sprite, Vector2 position, Vector2 size)
    {
        var image = CreateImage(parent, name, sprite);
        Place(image.rectTransform, position, size);
        image.preserveAspect = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var text = CreateText(image.transform, "Label", label, Vector2.zero, size, 25, FontStyle.Bold);
        Stretch(text.rectTransform);
        return button;
    }

    private static void ConfigureNineSlice(string path, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static void Set(SerializedObject source, string property, Object value) => source.FindProperty(property).objectReferenceValue = value;
    private static void SetArray(SerializedObject source, string property, Object[] values)
    {
        var array = source.FindProperty(property);
        array.arraySize = values.Length;
        for (var index = 0; index < values.Length; index++) array.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
    }
    private static void EnsureBuildSettings() { var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); if (!scenes.Exists(scene => scene.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
}
}
#endif
