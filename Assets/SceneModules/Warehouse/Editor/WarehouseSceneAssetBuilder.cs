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

namespace InkStone.SceneModules.Warehouse.Editor
{

public static class WarehouseSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    public const string ScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";

    [MenuItem("InkStone/Build Warehouse Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var rootObject = new GameObject("WarehouseSceneRoot");
        var root = rootObject.AddComponent<WarehouseSceneRoot>();
        var canvasObject = CreateCanvas();
        CreatePanel(canvasObject.transform);
        CreateText(canvasObject.transform, "Title", "InkStone Warehouse", new Vector2(0, 455), new Vector2(1200, 70), 48, FontStyle.Bold);
        CreateText(canvasObject.transform, "Instructions", "Select an item from the warehouse.", new Vector2(0, 385), new Vector2(1200, 55), 27, FontStyle.Normal);

        var itemsContainer = CreateContainer(canvasObject.transform);
        var itemRowTemplate = CreateItemRow(itemsContainer);
        var emptyText = CreateText(canvasObject.transform, "EmptyText", "Warehouse is empty.", new Vector2(0, 80), new Vector2(1000, 70), 30, FontStyle.Normal);
        emptyText.gameObject.SetActive(false);
        var feedbackText = CreateText(canvasObject.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, -330), new Vector2(1400, 60), 24, FontStyle.Normal);
        var returnButton = CreateButton(canvasObject.transform, "ReturnButton", "Return", new Vector2(0, -420), new Vector2(360, 80));

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_itemsContainer").objectReferenceValue = itemsContainer;
        serializedRoot.FindProperty("_itemRowTemplate").objectReferenceValue = itemRowTemplate;
        serializedRoot.FindProperty("_emptyText").objectReferenceValue = emptyText;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = feedbackText;
        serializedRoot.FindProperty("_returnButton").objectReferenceValue = returnButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EnsureBuildSettings();
        Debug.Log("Warehouse selection scene rebuilt and preserved existing Build Settings scenes.");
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

    private static RectTransform CreateContainer(Transform parent)
    {
        var container = new GameObject("ItemsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        container.transform.SetParent(parent, false);
        var rect = container.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1500, 510);
        rect.anchoredPosition = new Vector2(0, 75);
        var layout = container.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 18;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return rect;
    }

    private static WarehouseItemRowView CreateItemRow(Transform parent)
    {
        var rowObject = new GameObject("ItemRowTemplate", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(WarehouseItemRowView));
        rowObject.transform.SetParent(parent, false);
        rowObject.GetComponent<RectTransform>().sizeDelta = new Vector2(1450, 145);
        rowObject.GetComponent<Image>().color = new Color(0.15f, 0.17f, 0.18f, 1f);
        var layout = rowObject.GetComponent<LayoutElement>();
        layout.preferredWidth = 1450;
        layout.preferredHeight = 145;

        var nameText = CreateText(rowObject.transform, "ItemNameText", "Item name", new Vector2(-420, 32), new Vector2(520, 55), 30, FontStyle.Bold);
        var stateText = CreateText(rowObject.transform, "ItemStateText", "State: --", new Vector2(-420, -35), new Vector2(520, 45), 23, FontStyle.Normal);
        var scoreText = CreateText(rowObject.transform, "ItemScoreText", "Score: --", new Vector2(120, 0), new Vector2(300, 55), 25, FontStyle.Normal);
        var selectButton = CreateButton(rowObject.transform, "SelectButton", "Select", new Vector2(520, 0), new Vector2(260, 72));

        var row = rowObject.GetComponent<WarehouseItemRowView>();
        var serializedRow = new SerializedObject(row);
        serializedRow.FindProperty("_nameText").objectReferenceValue = nameText;
        serializedRow.FindProperty("_stateText").objectReferenceValue = stateText;
        serializedRow.FindProperty("_scoreText").objectReferenceValue = scoreText;
        serializedRow.FindProperty("_selectButton").objectReferenceValue = selectButton;
        serializedRow.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return row;
    }

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var knownPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (knownPaths.Add(scene.path))
            {
                scenes.Add(scene);
            }
        }

        if (knownPaths.Add(BootstrapScenePath))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(BootstrapScenePath, true));
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void CreatePanel(Transform parent)
    {
        var panel = new GameObject("Background", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.12f, 1f);
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.color = new Color(0.93f, 0.90f, 0.82f, 1f);
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.34f, 0.24f, 0.14f, 1f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        var labelText = CreateText(buttonObject.transform, "Label", label, Vector2.zero, size, 27, FontStyle.Bold);
        var labelRect = labelText.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        return button;
    }
}
}
#endif