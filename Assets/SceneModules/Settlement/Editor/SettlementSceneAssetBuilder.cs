#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using InkStone.GameContent.Art;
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
    public const string ScenePath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";
    private const string Art = "Assets/SceneModules/Settlement/Art/";
    private const string CatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";

    [MenuItem("InkStone/Build Settlement Scene")]
    public static void Build()
    {
        ConfigureAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("SettlementSceneRoot");
        var root = rootObject.AddComponent<SettlementSceneRoot>();
        var canvas = CreateCanvas();
        CreateImage(canvas.transform, "Background", "backgrounds/settlement_workshop_background.png", Vector2.zero, new Vector2(1080, 1920), Color.white, false);
        CreateSolid(canvas.transform, "BackdropShade", Vector2.zero, new Vector2(1080, 1920), new Color(0, 0, 0, .22f), false);

        var panel = CreateImage(canvas.transform, "SettlementPanel", "frames/settlement_card.png", new Vector2(0, -5), new Vector2(920, 1560), Color.white, true);
        var preview = CreateImage(panel.transform, "FinishedPreviewCard", "frames/summary_card_back.png", new Vector2(0, 235), new Vector2(710, 470), Color.white, false);
        var visual = CreateImage(preview.transform, "FinishedInkstoneVisual", null, new Vector2(0, 0), new Vector2(530, 330), Color.white, true);
        var name = CreateRow(panel.transform, "InkstoneNameRow", "buttons/btn_ink_name.png", new Vector2(0, -75), new Vector2(710, 130), 50);
        var grade = CreateRow(panel.transform, "GradeRow", "buttons/btn_grade.png", new Vector2(-185, -235), new Vector2(340, 132), 44);
        var score = CreateRow(panel.transform, "ScoreRow", "buttons/btn_score.png", new Vector2(185, -235), new Vector2(340, 132), 44);
        var value = CreateRow(panel.transform, "ValueRow", "buttons/btn_value.png", new Vector2(0, -390), new Vector2(710, 130), 48);
        var detail = CreateText(panel.transform, "Detail", "原石：--", new Vector2(0, -505), new Vector2(700, 52), 28, TextAnchor.MiddleCenter, new Color(.25f, .22f, .18f));
        var returnButton = CreateAction(panel.transform, "ReturnButton", "返回", "icons/icon_return.png", new Vector2(-190, -650), new Color(1f, 1f, 1f, 1f));
        var warehouseButton = CreateAction(panel.transform, "WarehouseButton", "仓库", "icons/icon_warehouse.png", new Vector2(190, -650), new Color(1f, .78f, .76f, 1f));

        var feedback = CreateSolid(panel.transform, "FeedbackPanel", new Vector2(0, -570), new Vector2(680, 86), new Color(.14f, .1f, .07f, .92f), false);
        var feedbackGroup = feedback.gameObject.AddComponent<CanvasGroup>();
        var feedbackText = CreateText(feedback.transform, "FeedbackText", "结算完成，正在入库", Vector2.zero, new Vector2(640, 70), 30, TextAnchor.MiddleCenter, Color.white);

        CreateSettingsEntry(canvas.transform);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var serialized = new SerializedObject(root);
        Set(serialized, "inkstoneNameText", name);
        Set(serialized, "qualityText", grade);
        Set(serialized, "scoreText", score);
        Set(serialized, "valueText", value);
        Set(serialized, "detailText", detail);
        Set(serialized, "finishedVisual", visual);
        Set(serialized, "artCatalog", AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(CatalogPath));
        Set(serialized, "returnButton", returnButton);
        Set(serialized, "warehouseButton", warehouseButton);
        Set(serialized, "feedbackPanel", feedbackGroup);
        Set(serialized, "feedbackText", feedbackText);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static GameObject CreateCanvas()
    {
        var canvasObject = new GameObject("SettlementCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        return canvasObject;
    }

    private static Image CreateImage(Transform parent, string name, string relativePath, Vector2 position, Vector2 size, Color color, bool preserveAspect)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = string.IsNullOrEmpty(relativePath) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(Art + relativePath);
        image.color = color;
        image.preserveAspect = preserveAspect;
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return image;
    }

    private static Image CreateSolid(Transform parent, string name, Vector2 position, Vector2 size, Color color, bool raycast)
    {
        var image = CreateImage(parent, name, null, position, size, color, false);
        image.sprite = null;
        image.raycastTarget = raycast;
        return image;
    }

    private static Text CreateRow(Transform parent, string name, string sprite, Vector2 position, Vector2 size, int fontSize)
    {
        var background = CreateImage(parent, name, sprite, position, size, Color.white, true);
        return CreateText(background.transform, "Value", string.Empty, new Vector2(size.x * .17f, 0), new Vector2(size.x * .56f, size.y * .7f), fontSize, TextAnchor.MiddleCenter, new Color(.16f, .14f, .12f));
    }

    private static Button CreateAction(Transform parent, string name, string label, string iconPath, Vector2 position, Color tint)
    {
        var image = CreateImage(parent, name, "frames/summary_card_back.png", position, new Vector2(330, 118), tint, false);
        image.type = Image.Type.Sliced;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var icon = CreateImage(image.transform, "Icon", iconPath, new Vector2(-92, 0), new Vector2(48, 48), Color.white, true);
        icon.raycastTarget = false;
        CreateText(image.transform, "Label", label, new Vector2(35, 0), new Vector2(200, 80), 36, TextAnchor.MiddleCenter, new Color(.2f, .16f, .12f));
        return button;
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return text;
    }

    private static void CreateSettingsEntry(Transform parent)
    {
        var prefab = Resources.Load<GameObject>("SettingsOverlayButton");
        if (prefab == null) return;
        var entry = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (entry == null) return;
        var rect = entry.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-38, -44);
    }

    private static void ConfigureAssets()
    {
        Configure(Art + "backgrounds/settlement_workshop_background.png", 2048, Vector4.zero);
        Configure(Art + "frames/settlement_card.png", 2048, Vector4.zero);
        Configure(Art + "frames/summary_card_back.png", 2048, new Vector4(80, 80, 80, 80));
        foreach (var path in Directory.GetFiles(Art + "buttons", "*.png")) Configure(path.Replace('\\', '/'), 2048, Vector4.zero);
        foreach (var path in Directory.GetFiles(Art + "icons", "*.png")) Configure(path.Replace('\\', '/'), 1024, Vector4.zero);
    }

    private static void Configure(string path, int maxSize, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maxSize;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static void Set(SerializedObject serialized, string name, UnityEngine.Object value)
    {
        serialized.FindProperty(name).objectReferenceValue = value;
    }

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(item => string.Equals(item.path, ScenePath, StringComparison.OrdinalIgnoreCase))) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
}
#endif
