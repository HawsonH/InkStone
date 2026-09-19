#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using InkStone.SceneModules.Design;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Design.Editor
{

public static class DesignSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    public const string ScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";

    [MenuItem("InkStone/Build Design Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var rootObject = new GameObject("DesignSceneRoot");
        var root = rootObject.AddComponent<DesignSceneRoot>();

        var canvasObject = new GameObject(
            "Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        CreatePanel(canvasObject.transform);
        CreateText(canvasObject.transform, "Title", "InkStone Design", new Vector2(0, 440), new Vector2(1200, 80), 50, FontStyle.Bold);
        var shapeText = CreateText(canvasObject.transform, "ShapeText", "Shape: --", new Vector2(-420, 340), new Vector2(360, 60), 27, FontStyle.Normal);
        var materialText = CreateText(canvasObject.transform, "MaterialText", "Material: --", new Vector2(0, 340), new Vector2(360, 60), 27, FontStyle.Normal);
        var gradeText = CreateText(canvasObject.transform, "GradeText", "Grade: --", new Vector2(420, 340), new Vector2(360, 60), 27, FontStyle.Normal);

        var classicName = CreateText(canvasObject.transform, "ClassicRouteName", "经典端砚", new Vector2(-440, 190), new Vector2(700, 60), 36, FontStyle.Bold);
        var classicDescription = CreateText(canvasObject.transform, "ClassicRouteDescription", "Route description", new Vector2(-440, 85), new Vector2(700, 130), 25, FontStyle.Normal);
        var classicButton = CreateButton(canvasObject.transform, "ClassicRouteButton", "Select", new Vector2(-440, -45));

        var landscapeName = CreateText(canvasObject.transform, "LandscapeRouteName", "山水端砚", new Vector2(440, 190), new Vector2(700, 60), 36, FontStyle.Bold);
        var landscapeDescription = CreateText(canvasObject.transform, "LandscapeRouteDescription", "Route description", new Vector2(440, 85), new Vector2(700, 130), 25, FontStyle.Normal);
        var landscapeButton = CreateButton(canvasObject.transform, "LandscapeRouteButton", "Select", new Vector2(440, -45));
        var returnButton = CreateButton(canvasObject.transform, "ReturnButton", "Return", new Vector2(0, -310));

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_shapeText").objectReferenceValue = shapeText;
        serializedRoot.FindProperty("_materialText").objectReferenceValue = materialText;
        serializedRoot.FindProperty("_gradeText").objectReferenceValue = gradeText;
        serializedRoot.FindProperty("_classicRouteNameText").objectReferenceValue = classicName;
        serializedRoot.FindProperty("_classicRouteDescriptionText").objectReferenceValue = classicDescription;
        serializedRoot.FindProperty("_classicRouteButton").objectReferenceValue = classicButton;
        serializedRoot.FindProperty("_landscapeRouteNameText").objectReferenceValue = landscapeName;
        serializedRoot.FindProperty("_landscapeRouteDescriptionText").objectReferenceValue = landscapeDescription;
        serializedRoot.FindProperty("_landscapeRouteButton").objectReferenceValue = landscapeButton;
        serializedRoot.FindProperty("_returnButton").objectReferenceValue = returnButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Design scene generated at '{ScenePath}' and appended to Build Settings.");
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

    private static Text CreateText(
        Transform parent,
        string name,
        string value,
        Vector2 position,
        Vector2 size,
        int fontSize,
        FontStyle style)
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

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(280, 80);
        rect.anchoredPosition = position;

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.34f, 0.24f, 0.14f, 1f);

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        var labelText = CreateText(buttonObject.transform, "Label", label, Vector2.zero, new Vector2(280, 80), 29, FontStyle.Bold);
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