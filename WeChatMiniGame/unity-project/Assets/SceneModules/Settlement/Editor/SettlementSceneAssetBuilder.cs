#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using InkStone.GameContent.Art;
using InkStone.Shared;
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
    private const string V04Art = Art + "UIv04/";
    private const string GeneratedArt = V04Art + "Generated/";
    private const string CatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";

    [MenuItem("InkStone/Build Settlement Scene")]
    public static void Build()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        ConfigureAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("SettlementSceneRoot");
        var root = rootObject.AddComponent<SettlementSceneRoot>();
        var canvas = CreateCanvas();
        CreateImage(canvas.transform, "Background", "UIv04/settlement_background.png", Vector2.zero, new Vector2(1080, 1920), Color.white, false);

        var panel = CreateImage(canvas.transform, "SettlementPanel", "UIv04/Generated/settlement_panel_generated.png", new Vector2(0, -12), new Vector2(960, 1650), Color.white, true);
        var preview = CreateImage(panel.transform, "FinishedPreviewCard", "UIv04/finished_card_neutral.png", new Vector2(0, 250), new Vector2(760, 510), Color.white, true);
        var visual = CreateImage(preview.transform, "FinishedInkstoneVisual", null, new Vector2(0, 6), new Vector2(590, 360), Color.white, true);
        var name = CreateText(panel.transform, "InkstoneNameText", "端砚", new Vector2(0, -73), new Vector2(720, 84), 48, TextAnchor.MiddleCenter, new Color(.22f, .16f, .11f));
        var grade = CreateText(panel.transform, "QualityText", "评价：--", new Vector2(-190, -188), new Vector2(350, 68), 31, TextAnchor.MiddleCenter, new Color(.25f, .19f, .13f));
        var score = CreateText(panel.transform, "ScoreText", "总分：--", new Vector2(190, -188), new Vector2(350, 68), 31, TextAnchor.MiddleCenter, new Color(.25f, .19f, .13f));
        var value = CreateText(panel.transform, "ValueText", "价值：--", new Vector2(0, -285), new Vector2(700, 68), 34, TextAnchor.MiddleCenter, new Color(.25f, .19f, .13f));
        var detail = CreateText(panel.transform, "DetailText", "材质：--\n纹样：--\n工序分数：--", new Vector2(0, -445), new Vector2(710, 180), 27, TextAnchor.UpperCenter, new Color(.25f, .19f, .13f));
        var returnButton = CreateAction(panel.transform, "ReturnButton", "返回", "UIv04/button_return.png", new Vector2(-205, -650), new Color(1f, 1f, 1f, 1f));
        var warehouseButton = CreateAction(panel.transform, "WarehouseButton", "查看成品", "UIv04/button_view_finished.png", new Vector2(205, -650), new Color(1f, 1f, 1f, 1f));

        var feedback = CreateSolid(panel.transform, "FeedbackPanel", new Vector2(0, -555), new Vector2(710, 76), new Color(.20f, .15f, .10f, .78f), false);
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
        SceneModuleViewport.EnsureCamera(scene);
        SceneModuleViewport.EnsureCover(scene, "Background");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("InkStone/Repair Settlement Generated Panel")]
    public static void RepairGeneratedPanel()
    {
        ConfigureAssets();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var generatedPanel = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedArt + "settlement_panel_generated.png");
        if (generatedPanel == null)
            throw new InvalidOperationException("Missing generated settlement panel art.");

        Image target = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name != "SettlementPanel") continue;
                target = image;
                break;
            }
            if (target != null) break;
        }

        if (target == null)
            throw new InvalidOperationException("Settlement scene has no SettlementPanel image.");

        target.sprite = generatedPanel;
        target.type = Image.Type.Sliced;
        target.preserveAspect = true;
        target.color = Color.white;
        target.raycastTarget = false;
        EditorUtility.SetDirty(target);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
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
        var image = CreateImage(parent, name, iconPath, position, new Vector2(330, 118), tint, true);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        CreateText(image.transform, "Label", label, Vector2.zero, new Vector2(280, 80), 32, TextAnchor.MiddleCenter, new Color(.2f, .16f, .12f));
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
        Configure(V04Art + "settlement_background.png", 4096, Vector4.zero);
        Configure(V04Art + "results_main_panel.png", 4096, new Vector4(120, 120, 120, 120));
        Configure(V04Art + "finished_card_neutral.png", 2048, new Vector4(80, 80, 80, 80));
        Configure(V04Art + "button_return.png", 2048, Vector4.zero);
        Configure(V04Art + "button_view_finished.png", 2048, Vector4.zero);
        Configure(GeneratedArt + "settlement_panel_generated.png", 4096, new Vector4(96, 96, 96, 96));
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
