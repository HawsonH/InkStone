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

namespace InkStone.SceneModules.Carving.Editor
{

public static class CarvingSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    public const string ScenePath = "Assets/SceneModules/Carving/Scenes/Carving.unity";

    [MenuItem("InkStone/Build Carving Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var rootObject = new GameObject("CarvingSceneRoot");
        var root = rootObject.AddComponent<CarvingSceneRoot>();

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
        CreateText(canvasObject.transform, "Title", "InkStone Carving", new Vector2(0, 440), new Vector2(1200, 80), 50, FontStyle.Bold);
        var routeText = CreateText(canvasObject.transform, "RouteText", "Route: --", new Vector2(0, 340), new Vector2(1100, 60), 30, FontStyle.Normal);
        var processText = CreateText(canvasObject.transform, "ProcessText", "Process: --", new Vector2(0, 275), new Vector2(1100, 60), 30, FontStyle.Normal);
        var scoreText = CreateText(canvasObject.transform, "ScoreText", "Score: 0", new Vector2(0, 185), new Vector2(800, 70), 38, FontStyle.Bold);
        var feedbackText = CreateText(canvasObject.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, 105), new Vector2(1300, 60), 25, FontStyle.Normal);

        var outlineButton = CreateButton(canvasObject.transform, "OutlineCarvingButton", "Outline Carving (+30)", new Vector2(-500, -40), new Vector2(390, 85));
        var detailButton = CreateButton(canvasObject.transform, "DetailCarvingButton", "Detail Carving (+40)", new Vector2(0, -40), new Vector2(390, 85));
        var polishButton = CreateButton(canvasObject.transform, "PolishEdgesButton", "Polish Edges (+30)", new Vector2(500, -40), new Vector2(390, 85));
        var finishButton = CreateButton(canvasObject.transform, "FinishCarvingButton", "Finish Carving", new Vector2(-230, -230), new Vector2(360, 85));
        var returnButton = CreateButton(canvasObject.transform, "ReturnButton", "Return", new Vector2(230, -230), new Vector2(360, 85));

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_routeText").objectReferenceValue = routeText;
        serializedRoot.FindProperty("_processText").objectReferenceValue = processText;
        serializedRoot.FindProperty("_scoreText").objectReferenceValue = scoreText;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = feedbackText;
        serializedRoot.FindProperty("_outlineCarvingButton").objectReferenceValue = outlineButton;
        serializedRoot.FindProperty("_detailCarvingButton").objectReferenceValue = detailButton;
        serializedRoot.FindProperty("_polishEdgesButton").objectReferenceValue = polishButton;
        serializedRoot.FindProperty("_finishButton").objectReferenceValue = finishButton;
        serializedRoot.FindProperty("_returnButton").objectReferenceValue = returnButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Carving scene generated at '{ScenePath}' and appended to Build Settings.");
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