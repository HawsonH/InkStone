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

namespace InkStone.SceneModules.Shop.Editor
{

public static class ShopSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Shop/Scenes/Shop.unity";

    [MenuItem("InkStone/Build Shop Scene (Legacy)")]
    public static void BuildLegacy()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("ShopSceneRoot");
        var root = rootObject.AddComponent<ShopSceneRoot>();
        var canvas = CreateCanvas();
        CreateBackground(canvas.transform);
        CreateText(canvas.transform, "Title", "Sell Finished Inkstones", new Vector2(0, 500), new Vector2(1700, 60), 42, FontStyle.Bold);
        CreateText(canvas.transform, "Instructions", "Select a completed inkstone and confirm to submit a sale request. No inventory or currency changes here.", new Vector2(0, 435), new Vector2(1700, 55), 21);

        var inkstonesContainer = CreateScrollArea(canvas.transform);
        var inkstoneTemplate = CreateFinishedInkstoneRow(inkstonesContainer);
        var emptyInkstones = CreateText(canvas.transform, "EmptyInkstonesText", "No finished inkstones available for sale.", new Vector2(0, 145), new Vector2(1100, 60), 25);
        emptyInkstones.gameObject.SetActive(false);
        var selectedInkstone = CreateText(canvas.transform, "SelectedInkstoneText", "Selected Inkstone: None", new Vector2(0, -235), new Vector2(1700, 70), 21, FontStyle.Bold);
        var feedback = CreateText(canvas.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, -290), new Vector2(1600, 60), 22);
        var confirm = CreateButton(canvas.transform, "ConfirmButton", "Confirm Sale", new Vector2(-230, -385), new Vector2(380, 72));
        var returnButton = CreateButton(canvas.transform, "ReturnButton", "Return", new Vector2(230, -385), new Vector2(300, 72));

        var serialized = new SerializedObject(root);
        Set(serialized, "_inkstonesContainer", inkstonesContainer);
        Set(serialized, "_inkstoneRowTemplate", inkstoneTemplate);
        Set(serialized, "_selectedInkstoneText", selectedInkstone);
        Set(serialized, "_feedbackText", feedback);
        Set(serialized, "_emptyInkstonesText", emptyInkstones);
        Set(serialized, "_confirmButton", confirm);
        Set(serialized, "_returnButton", returnButton);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EnsureBuildSettings();
        Debug.Log("Shop scene rebuilt and appended uniquely to Build Settings.");
    }

    private static GameObject CreateCanvas()
    {
        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return canvasObject;
    }

    private static RectTransform CreateScrollArea(Transform parent)
    {
        var scrollObject = new GameObject("FinishedInkstonesScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObject.transform.SetParent(parent, false);
        Place(scrollObject.GetComponent<RectTransform>(), new Vector2(0, 90), new Vector2(1560, 540));
        scrollObject.GetComponent<Image>().color = new Color(0.11f, 0.13f, 0.15f, 0.96f);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollObject.transform, false);
        Stretch(viewport.GetComponent<RectTransform>(), 12);
        viewport.GetComponent<Image>().color = new Color(1, 1, 1, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("FinishedInkstonesContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.offsetMin = new Vector2(0, 0);
        contentRect.offsetMax = new Vector2(0, 0);
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        return contentRect;
    }

    private static ShopFinishedInkstoneRowView CreateFinishedInkstoneRow(RectTransform parent)
    {
        var rowObject = new GameObject("FinishedInkstoneRowTemplate", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(ShopFinishedInkstoneRowView));
        rowObject.transform.SetParent(parent, false);
        rowObject.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 145);
        rowObject.GetComponent<Image>().color = new Color(0.16f, 0.18f, 0.20f, 1);
        rowObject.GetComponent<LayoutElement>().preferredHeight = 145;
        var name = CreateRowText(rowObject.transform, "InkstoneNameText", string.Empty, new Vector2(20, -12), new Vector2(1030, 32), 24, FontStyle.Bold);
        var route = CreateRowText(rowObject.transform, "InkstoneRouteText", string.Empty, new Vector2(20, -50), new Vector2(510, 32), 19);
        var totalScore = CreateRowText(rowObject.transform, "InkstoneTotalScoreText", string.Empty, new Vector2(540, -50), new Vector2(490, 32), 19);
        var salePrice = CreateRowText(rowObject.transform, "InkstoneSalePriceText", string.Empty, new Vector2(20, -98), new Vector2(1010, 32), 19, FontStyle.Bold);
        var select = CreateAnchoredButton(rowObject.transform, "SelectButton", "Select", new Vector2(1210, -36), new Vector2(250, 72));

        var row = rowObject.GetComponent<ShopFinishedInkstoneRowView>();
        var serialized = new SerializedObject(row);
        Set(serialized, "_nameText", name);
        Set(serialized, "_routeText", route);
        Set(serialized, "_totalScoreText", totalScore);
        Set(serialized, "_salePriceText", salePrice);
        Set(serialized, "_selectButton", select);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return row;
    }

    private static Text CreateRowText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal)
    {
        var text = CreateText(parent, name, value, Vector2.zero, size, fontSize, style);
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        text.alignment = TextAnchor.MiddleLeft;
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
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.94f, 0.91f, 0.83f, 1);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        gameObject.transform.SetParent(parent, false);
        Place(gameObject.GetComponent<RectTransform>(), position, size);
        var image = gameObject.GetComponent<Image>();
        image.color = new Color(0.40f, 0.27f, 0.13f, 1);
        var button = gameObject.GetComponent<Button>();
        button.targetGraphic = image;
        var text = CreateText(gameObject.transform, "Label", label, Vector2.zero, size, 21, FontStyle.Bold);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        return button;
    }

    private static void CreateBackground(Transform parent)
    {
        var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(parent, false);
        Stretch(background.GetComponent<RectTransform>(), 0);
        background.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.11f, 1);
        background.transform.SetAsFirstSibling();
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Set(SerializedObject target, string property, UnityEngine.Object value) =>
        target.FindProperty(property).objectReferenceValue = value;

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Every non-Shop entry is deliberately preserved exactly as-is, including anomalies.
            scenes.Add(scene);
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
}
#endif