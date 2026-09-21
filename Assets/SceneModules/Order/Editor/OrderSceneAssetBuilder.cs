#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order.Editor
{

public static class OrderSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    public const string ScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";

    [MenuItem("InkStone/Build Order Scene (Legacy)")]
    public static void BuildLegacy()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("OrderSceneRoot");
        var root = rootObject.AddComponent<OrderSceneRoot>();
        var canvas = CreateCanvas();
        CreateBackground(canvas.transform);
        CreateText(canvas.transform, "Title", "InkStone Orders", new Vector2(0, 500), new Vector2(1700, 60), 42, FontStyle.Bold);
        CreateText(canvas.transform, "Instructions", "Select an order and a finished inkstone, then confirm delivery.", new Vector2(0, 450), new Vector2(1700, 44), 22);
        CreateText(canvas.transform, "OrdersHeading", "Orders", new Vector2(-465, 400), new Vector2(790, 40), 27, FontStyle.Bold);
        CreateText(canvas.transform, "InkstonesHeading", "Finished Inkstones", new Vector2(465, 400), new Vector2(790, 40), 27, FontStyle.Bold);

        var ordersContainer = CreateScrollArea(canvas.transform, "Orders", new Vector2(-465, 170), new Vector2(820, 410));
        var orderTemplate = CreateOrderRow(ordersContainer);
        var inkstonesContainer = CreateScrollArea(canvas.transform, "Inkstones", new Vector2(465, 170), new Vector2(820, 410));
        var inkstoneTemplate = CreateInkstoneRow(inkstonesContainer);
        var emptyOrders = CreateText(canvas.transform, "EmptyOrdersText", "No orders available.", new Vector2(-465, 170), new Vector2(700, 50), 23);
        var emptyInkstones = CreateText(canvas.transform, "EmptyInkstonesText", "No finished inkstones available.", new Vector2(465, 170), new Vector2(700, 50), 23);
        emptyOrders.gameObject.SetActive(false);
        emptyInkstones.gameObject.SetActive(false);

        var selectedOrder = CreateText(canvas.transform, "SelectedOrderText", "Selected Order: None", new Vector2(-465, -70), new Vector2(820, 42), 22);
        var selectedInkstone = CreateText(canvas.transform, "SelectedInkstoneText", "Selected Inkstone: None", new Vector2(465, -70), new Vector2(820, 42), 22);
        var feedback = CreateText(canvas.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, -135), new Vector2(1700, 85), 22);
        var confirm = CreateButton(canvas.transform, "ConfirmButton", "Confirm Delivery", new Vector2(-220, -225), new Vector2(360, 70));
        var returnButton = CreateButton(canvas.transform, "ReturnButton", "Return", new Vector2(220, -225), new Vector2(300, 70));

        var serialized = new SerializedObject(root);
        Set(serialized, "_ordersContainer", ordersContainer);
        Set(serialized, "_orderRowTemplate", orderTemplate);
        Set(serialized, "_inkstonesContainer", inkstonesContainer);
        Set(serialized, "_inkstoneRowTemplate", inkstoneTemplate);
        Set(serialized, "_selectedOrderText", selectedOrder);
        Set(serialized, "_selectedInkstoneText", selectedInkstone);
        Set(serialized, "_feedbackText", feedback);
        Set(serialized, "_emptyOrdersText", emptyOrders);
        Set(serialized, "_emptyInkstonesText", emptyInkstones);
        Set(serialized, "_confirmButton", confirm);
        Set(serialized, "_returnButton", returnButton);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EnsureBuildSettings();
        Debug.Log("Order scene rebuilt and appended uniquely to preserved Build Settings.");
    }

    private static GameObject CreateCanvas()
    {
        var value = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        value.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = value.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return value;
    }

    private static RectTransform CreateScrollArea(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var viewportObject = new GameObject(name + "Viewport", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
        viewportObject.transform.SetParent(parent, false);
        var viewport = viewportObject.GetComponent<RectTransform>();
        Place(viewport, position, size);
        viewportObject.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.16f, 0.94f);
        viewportObject.GetComponent<Mask>().showMaskGraphic = true;
        var contentObject = new GameObject(name + "Container", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewport, false);
        var content = contentObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = Vector2.zero;
        var layout = contentObject.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.spacing = 10;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = contentObject.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = viewportObject.GetComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        return content;
    }

    private static OrderItemRowView CreateOrderRow(Transform parent)
    {
        var rowObject = CreateRowObject(parent, "OrderRowTemplate", 165);
        var row = rowObject.AddComponent<OrderItemRowView>();
        var name = CreateAnchoredText(rowObject.transform, "OrderNameText", new Vector2(12, -8), new Vector2(580, 28), 23, FontStyle.Bold);
        var description = CreateAnchoredText(rowObject.transform, "OrderDescriptionText", new Vector2(12, -39), new Vector2(580, 45), 17);
        var requirement = CreateAnchoredText(rowObject.transform, "OrderRequirementText", new Vector2(12, -89), new Vector2(580, 25), 17);
        var reward = CreateAnchoredText(rowObject.transform, "OrderRewardText", new Vector2(12, -119), new Vector2(580, 25), 17);
        var button = CreateAnchoredButton(rowObject.transform, "SelectOrderButton", "Select Order", new Vector2(610, -52), new Vector2(165, 55));
        var serialized = new SerializedObject(row);
        Set(serialized, "_nameText", name); Set(serialized, "_descriptionText", description);
        Set(serialized, "_requirementText", requirement); Set(serialized, "_rewardText", reward);
        Set(serialized, "_selectButton", button); serialized.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return row;
    }

    private static OrderInkstoneRowView CreateInkstoneRow(Transform parent)
    {
        var rowObject = CreateRowObject(parent, "InkstoneRowTemplate", 125);
        var row = rowObject.AddComponent<OrderInkstoneRowView>();
        var name = CreateAnchoredText(rowObject.transform, "InkstoneNameText", new Vector2(12, -10), new Vector2(580, 28), 23, FontStyle.Bold);
        var route = CreateAnchoredText(rowObject.transform, "InkstoneRouteText", new Vector2(12, -48), new Vector2(580, 25), 18);
        var score = CreateAnchoredText(rowObject.transform, "InkstoneScoreText", new Vector2(12, -80), new Vector2(580, 25), 18);
        var button = CreateAnchoredButton(rowObject.transform, "SelectInkstoneButton", "Select Inkstone", new Vector2(600, -38), new Vector2(180, 55));
        var serialized = new SerializedObject(row);
        Set(serialized, "_nameText", name); Set(serialized, "_routeText", route);
        Set(serialized, "_scoreText", score); Set(serialized, "_selectButton", button);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return row;
    }

    private static GameObject CreateRowObject(Transform parent, string name, float height)
    {
        var row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0, height);
        row.GetComponent<Image>().color = new Color(0.20f, 0.18f, 0.15f, 1);
        row.GetComponent<LayoutElement>().preferredHeight = height;
        return row;
    }

    private static Text CreateAnchoredText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal)
    {
        var text = CreateText(parent, name, string.Empty, Vector2.zero, size, fontSize, style);
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        text.alignment = TextAnchor.UpperLeft;
        return text;
    }

    private static Button CreateAnchoredButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        var button = CreateButton(parent, name, label, Vector2.zero, size);
        var rect = button.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        return button;
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        gameObject.transform.SetParent(parent, false);
        Place(gameObject.GetComponent<RectTransform>(), position, size);
        var text = gameObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value; text.fontSize = fontSize; text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter; text.color = new Color(0.94f, 0.91f, 0.83f, 1);
        text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        gameObject.transform.SetParent(parent, false);
        Place(gameObject.GetComponent<RectTransform>(), position, size);
        var image = gameObject.GetComponent<Image>(); image.color = new Color(0.40f, 0.27f, 0.13f, 1);
        var button = gameObject.GetComponent<Button>(); button.targetGraphic = image;
        var text = CreateText(gameObject.transform, "Label", label, Vector2.zero, size, 20, FontStyle.Bold);
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        return button;
    }

    private static void CreateBackground(Transform parent)
    {
        var value = new GameObject("Background", typeof(RectTransform), typeof(Image));
        value.transform.SetParent(parent, false);
        var rect = value.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        value.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.11f, 1);
        value.transform.SetAsFirstSibling();
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size; rect.anchoredPosition = position;
    }

    private static void Set(SerializedObject target, string property, UnityEngine.Object value) =>
        target.FindProperty(property).objectReferenceValue = value;

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase)) continue;
            if (paths.Add(scene.path)) scenes.Add(scene);
        }

        if (paths.Add(BootstrapScenePath)) scenes.Insert(0, new EditorBuildSettingsScene(BootstrapScenePath, true));
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
}
#endif