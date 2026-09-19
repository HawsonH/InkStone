#if UNITY_EDITOR
using System.IO;
using InkStone.SceneModules.Quarry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Quarry.Editor
{

public static class QuarrySceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    public const string ScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";

    [MenuItem("InkStone/Build Quarry Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var rootObject = new GameObject("QuarrySceneRoot");
        var root = rootObject.AddComponent<QuarrySceneRoot>();

        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        CreatePanel(canvasObject.transform);
        CreateText(canvasObject.transform, "Title", "InkStone Quarry", new Vector2(0, 300), 52, FontStyle.Bold);
        var staminaText = CreateText(canvasObject.transform, "StaminaText", "Stamina: --", new Vector2(0, 175), 34, FontStyle.Normal);
        var feedbackText = CreateText(canvasObject.transform, "FeedbackText", "Waiting for navigation input...", new Vector2(0, 90), 26, FontStyle.Normal);
        var quarryButton = CreateButton(canvasObject.transform, "QuarryButton", "Quarry Stone", new Vector2(-180, -90));
        var cancelButton = CreateButton(canvasObject.transform, "CancelButton", "Return", new Vector2(180, -90));

        var serializedRoot = new SerializedObject(root);
        serializedRoot.FindProperty("_staminaText").objectReferenceValue = staminaText;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = feedbackText;
        serializedRoot.FindProperty("_quarryButton").objectReferenceValue = quarryButton;
        serializedRoot.FindProperty("_cancelButton").objectReferenceValue = cancelButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Quarry scene generated at '{ScenePath}'.");
    }

    private static void EnsureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(BootstrapScenePath, true),
            new EditorBuildSettingsScene(ScenePath, true)
        };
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
        int fontSize,
        FontStyle style)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(900, 80);
        rect.anchoredPosition = position;

        var text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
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
        rect.sizeDelta = new Vector2(280, 90);
        rect.anchoredPosition = position;

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.34f, 0.24f, 0.14f, 1f);

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        var labelText = CreateText(buttonObject.transform, "Label", label, Vector2.zero, 30, FontStyle.Bold);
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
