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

namespace InkStone.SceneModules.Settlement.Editor
{

public static class SettlementSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    public const string ScenePath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";

    [MenuItem("InkStone/Build Settlement Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var rootObject = new GameObject("SettlementSceneRoot");
        var root = rootObject.AddComponent<SettlementSceneRoot>();

        var canvasObject = new GameObject(
            "Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        CreatePanel(canvasObject.transform);
        CreateText(canvasObject.transform, "Title", "InkStone Settlement", new Vector2(0, 440), new Vector2(1200, 80), 50, FontStyle.Bold);
        var routeText = CreateText(canvasObject.transform, "RouteText", "Finished Inkstone: --", new Vector2(0, 320), new Vector2(1300, 100), 30, FontStyle.Normal);
        var breakdownText = CreateText(canvasObject.transform, "ScoreBreakdownText", "Waiting for score data...", new Vector2(0, 115), new Vector2(1000, 250), 29, FontStyle.Normal);
        var totalText = CreateText(canvasObject.transform, "TotalScoreText", "Total Score: --", new Vector2(0, -55), new Vector2(900, 80), 42, FontStyle.Bold);
        var feedbackText = CreateText(canvasObject.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, -145), new Vector2(1300, 60), 25, FontStyle.Normal);
        var confirmButton = CreateButton(canvasObject.transform, "ConfirmButton", "Confirm Result", new Vector2(-230, -275), new Vector2(360, 85));
        var cancelButton = CreateButton(canvasObject.transform, "CancelButton", "Cancel", new Vector2(230, -275), new Vector2(360, 85));

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_routeText").objectReferenceValue = routeText;
        serializedRoot.FindProperty("_scoreBreakdownText").objectReferenceValue = breakdownText;
        serializedRoot.FindProperty("_totalScoreText").objectReferenceValue = totalText;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = feedbackText;
        serializedRoot.FindProperty("_confirmButton").objectReferenceValue = confirmButton;
        serializedRoot.FindProperty("_cancelButton").objectReferenceValue = cancelButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Settlement scene generated at '{ScenePath}' and appended to Build Settings.");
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