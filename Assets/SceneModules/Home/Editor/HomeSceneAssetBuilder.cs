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

namespace InkStone.SceneModules.Home.Editor
{

public static class HomeSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Home/Scenes/Home.unity";
    private static readonly string[] PreservedScenePaths =
    {
        "Assets/Bootstrap/Scenes/Bootstrap.unity",
        "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
        "Assets/SceneModules/Design/Scenes/Design.unity",
        "Assets/SceneModules/Carving/Scenes/Carving.unity",
        "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity",
        "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
        "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity",
        "Assets/SceneModules/Map/Scenes/Map.unity"
    };

    [MenuItem("InkStone/Build Home Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("HomeSceneRoot");
        var root = rootObject.AddComponent<HomeSceneRoot>();
        var canvas = CreateCanvas();
        CreateBackground(canvas.transform);

        var title = CreateText(canvas.transform, "TitleText", "Waiting for navigation input...",
            new Vector2(0, 300), new Vector2(1400, 100), 64, FontStyle.Bold);
        var subtitle = CreateText(canvas.transform, "SubtitleText", string.Empty,
            new Vector2(0, 205), new Vector2(1500, 80), 32, FontStyle.Normal);
        var instructions = CreateText(canvas.transform, "InstructionsText", "Choose what you want to do next.",
            new Vector2(0, 110), new Vector2(1200, 60), 27, FontStyle.Normal);
        var enterMap = CreateButton(canvas.transform, "EnterMapButton", "Enter Map", new Vector2(0, 20));
        var openWarehouse = CreateButton(canvas.transform, "OpenWarehouseButton", "Open Warehouse", new Vector2(0, -85));
        var exitGame = CreateButton(canvas.transform, "ExitGameButton", "Exit Game", new Vector2(0, -190));
        var feedback = CreateText(canvas.transform, "FeedbackText", string.Empty,
            new Vector2(0, -310), new Vector2(1400, 70), 26, FontStyle.Normal);

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_titleText").objectReferenceValue = title;
        serializedRoot.FindProperty("_subtitleText").objectReferenceValue = subtitle;
        serializedRoot.FindProperty("_instructionsText").objectReferenceValue = instructions;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = feedback;
        serializedRoot.FindProperty("_enterMapButton").objectReferenceValue = enterMap;
        serializedRoot.FindProperty("_openWarehouseButton").objectReferenceValue = openWarehouse;
        serializedRoot.FindProperty("_exitGameButton").objectReferenceValue = exitGame;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Home scene rebuilt with automatic UI binding and appended to Build Settings.");
    }

    private static GameObject CreateCanvas()
    {
        var owner = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = owner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return owner;
    }

    private static void CreateBackground(Transform parent)
    {
        var owner = new GameObject("Background", typeof(RectTransform), typeof(Image));
        owner.transform.SetParent(parent, false);
        var rect = owner.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        owner.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.11f, 1f);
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
        var rect = owner.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var text = owner.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.color = new Color(0.94f, 0.90f, 0.80f, 1f);
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position)
    {
        var size = new Vector2(460, 82);
        var owner = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        owner.transform.SetParent(parent, false);
        var rect = owner.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var image = owner.GetComponent<Image>();
        image.color = new Color(0.33f, 0.24f, 0.14f, 1f);
        var button = owner.GetComponent<Button>();
        button.targetGraphic = image;
        var text = CreateText(owner.transform, "Label", label, Vector2.zero, size, 28, FontStyle.Bold);
        var textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        return button;
    }

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in PreservedScenePaths)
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

        if (known.Add(ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
}
#endif