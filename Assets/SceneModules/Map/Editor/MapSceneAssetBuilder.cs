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

namespace InkStone.SceneModules.Map.Editor
{

public static class MapSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private static readonly string[] ExistingScenePaths =
    {
        BootstrapScenePath,
        "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
        "Assets/SceneModules/Design/Scenes/Design.unity",
        "Assets/SceneModules/Carving/Scenes/Carving.unity",
        "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
        "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
        "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity"
    };

    public const string ScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";

    [MenuItem("InkStone/Build Map Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("MapSceneRoot");
        var root = rootObject.AddComponent<MapSceneRoot>();
        var canvas = CreateCanvas();
        CreatePanel(canvas.transform);
        CreateText(canvas.transform, "Title", "InkStone Map", new Vector2(0, 465), new Vector2(1200, 65), 46, FontStyle.Bold);
        CreateText(canvas.transform, "Instructions", "Select a quarry location and stone material.", new Vector2(0, 405), new Vector2(1300, 50), 26, FontStyle.Normal);
        var container = CreateContainer(canvas.transform);
        var template = CreateLocationRow(container);
        var emptyText = CreateText(canvas.transform, "EmptyText", "No locations are available.", new Vector2(0, 70), new Vector2(1100, 60), 30, FontStyle.Normal);
        emptyText.gameObject.SetActive(false);
        var feedback = CreateText(canvas.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, -365), new Vector2(1400, 50), 24, FontStyle.Normal);
        var returnButton = CreateButton(canvas.transform, "ReturnButton", "Return", new Vector2(0, -445), new Vector2(340, 70));

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_locationsContainer").objectReferenceValue = container;
        serializedRoot.FindProperty("_locationRowTemplate").objectReferenceValue = template;
        serializedRoot.FindProperty("_emptyText").objectReferenceValue = emptyText;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = feedback;
        serializedRoot.FindProperty("_returnButton").objectReferenceValue = returnButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Map scene rebuilt and appended after the preserved existing Build Settings scenes.");
    }

    private static GameObject CreateCanvas()
    {
        var gameObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        gameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = gameObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return gameObject;
    }

    private static RectTransform CreateContainer(Transform parent)
    {
        var gameObject = new GameObject("LocationsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1450, 650);
        rect.anchoredPosition = new Vector2(0, 15);
        var layout = gameObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 18;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return rect;
    }

    private static MapLocationRowView CreateLocationRow(RectTransform parent)
    {
        var rowObject = new GameObject("LocationRowTemplate", typeof(RectTransform), typeof(Image), typeof(MapLocationRowView));
        rowObject.transform.SetParent(parent, false);
        rowObject.GetComponent<RectTransform>().sizeDelta = new Vector2(1400, 180);
        rowObject.GetComponent<Image>().color = new Color(0.15f, 0.17f, 0.19f, 1f);
        var name = CreateText(rowObject.transform, "LocationNameText", "Location", new Vector2(-285, 55), new Vector2(750, 45), 30, FontStyle.Bold);
        var description = CreateText(rowObject.transform, "LocationDescriptionText", "Description", new Vector2(-285, 2), new Vector2(750, 58), 22, FontStyle.Normal);
        var material = CreateText(rowObject.transform, "MaterialText", "Material", new Vector2(-285, -55), new Vector2(750, 40), 24, FontStyle.Bold);
        var select = CreateButton(rowObject.transform, "SelectButton", "Select", new Vector2(490, 0), new Vector2(260, 75));
        var serializedRow = new SerializedObject(rowObject.GetComponent<MapLocationRowView>());
        serializedRow.FindProperty("_nameText").objectReferenceValue = name;
        serializedRow.FindProperty("_descriptionText").objectReferenceValue = description;
        serializedRow.FindProperty("_materialText").objectReferenceValue = material;
        serializedRow.FindProperty("_selectButton").objectReferenceValue = select;
        serializedRow.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return rowObject.GetComponent<MapLocationRowView>();
    }

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in ExistingScenePaths)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Required existing scene is missing: {path}", path);
            }

            if (known.Add(path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void CreatePanel(Transform parent)
    {
        var gameObject = new GameObject("Background", typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        gameObject.GetComponent<Image>().color = new Color(0.07f, 0.10f, 0.11f, 1f);
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var text = gameObject.GetComponent<Text>();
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
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var image = gameObject.GetComponent<Image>();
        image.color = new Color(0.32f, 0.24f, 0.14f, 1f);
        var button = gameObject.GetComponent<Button>();
        button.targetGraphic = image;
        var labelText = CreateText(gameObject.transform, "Label", label, Vector2.zero, size, 25, FontStyle.Bold);
        var labelRect = labelText.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        return button;
    }
}
}
#endif