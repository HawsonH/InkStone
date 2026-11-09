#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.SceneModules.CraftPresentation;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Carving.Editor
{
/// <summary>Rebinds the existing carving interaction surface to authored v0.4 scenery and controls.</summary>
public static class CarvingUiV04SceneAssetBuilder
{
    private const string ScenePath = "Assets/SceneModules/Carving/Scenes/Carving.unity";
    private const string ArtRoot = "Assets/SceneModules/Carving/Art/UIv04/";
    private const string SharedArtRoot = "Assets/SceneModules/CraftPresentation/Art/UIv04/";

    [MenuItem("InkStone/Replace Carving UI With v0.4")]
    public static void Replace()
    {
        Configure(ArtRoot + "carving_background.png", false);
        Configure(ArtRoot + "button_return.png", false);
        Configure(SharedArtRoot + "progress_brush_vertical.png", false);
        Configure(SharedArtRoot + "progress_brush_fill.png", false);
        Configure(SharedArtRoot + "button_flag_action.png", false);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindFirstObjectByType<CarvingSceneRoot>();
        var workbench = UnityEngine.Object.FindFirstObjectByType<HandmakeWorkbench>();
        if (root == null || workbench == null) throw new InvalidOperationException("Carving scene is missing its root or workbench.");
        var camera = SceneModuleViewport.EnsureCamera(scene);
        var fixedPortraitViewport = camera.GetComponent<PortraitFixedDisplay>();
        if (fixedPortraitViewport != null)
            UnityEngine.Object.DestroyImmediate(fixedPortraitViewport);
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        var background = Find<SpriteRenderer>(scene, "Background");
        if (background == null) throw new InvalidOperationException("Carving background renderer is missing.");
        camera.cullingMask |= 1 << background.gameObject.layer;
        var backgroundSprite = Load(ArtRoot, "carving_background.png");
        background.sprite = backgroundSprite;
        background.color = Color.white;
        background.enabled = true;
        background.sortingOrder = -100;
        HandmakeSpriteUtil.EnsureUnlit(background);

        RemoveProgress(scene);
        var oldConfirm = FindTransform(scene, "ConfirmButton");
        if (oldConfirm != null) oldConfirm.gameObject.SetActive(false);

        var canvas = EnsureCanvas(scene);
        var safe = EnsureSafeArea(canvas.transform);
        var title = EnsureText(safe, "Title", new Vector2(.46f, .92f), new Vector2(640f, 70f), 38);
        title.text = "雕刻"; title.fontStyle = FontStyle.Bold; title.color = new Color(.23f, .16f, .10f, 1f);
        var stage = EnsureText(safe, "Stage", new Vector2(.46f, .875f), new Vector2(640f, 52f), 26);
        stage.color = new Color(.32f, .23f, .14f, 1f);
        var action = EnsureButton(safe, "ActionButton", Load(SharedArtRoot, "button_flag_action.png"), "继续", new Vector2(.72f, .085f), new Vector2(250f, 112f));
        action.gameObject.SetActive(false);
        EnsureButton(safe, "ReturnButton", Load(ArtRoot, "button_return.png"), "返回", new Vector2(.17f, .085f), new Vector2(210f, 94f));

        var pedestal = Find<SpriteRenderer>(scene, "V04Pedestal");
        if (pedestal == null)
        {
            var owner = new GameObject("V04Pedestal", typeof(SpriteRenderer));
            pedestal = owner.GetComponent<SpriteRenderer>();
            pedestal.enabled = false;
        }
        var serialized = new SerializedObject(workbench);
        Set(serialized, "targetCamera", camera); Set(serialized, "backgroundRenderer", background);
        Set(serialized, "pedestalRenderer", pedestal); Set(serialized, "canvas", canvas);
        Set(serialized, "titleText", title); Set(serialized, "stageText", stage);
        Set(serialized, "progressFill", null); Set(serialized, "progressText", null);
        Set(serialized, "actionButton", action); Set(serialized, "actionText", action.GetComponentInChildren<Text>(true));
        Set(serialized, "backgroundSprite", backgroundSprite);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("InkStone/Repair/Remove Carving Progress Only")]
    public static void RemoveProgressOnly()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RemoveProgress(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (setup.Any(entry => entry.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity", OpenSceneMode.Single);
        }
    }

    public static void RemoveProgress(UnityEngine.SceneManagement.Scene scene)
    {
        var workbench = Find<HandmakeWorkbench>(scene, "HandmakeWorkbench");
        if (workbench == null)
            workbench = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<HandmakeWorkbench>(true)).Single();
        var serialized = new SerializedObject(workbench);
        Set(serialized, "progressFill", null);
        Set(serialized, "progressText", null);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        foreach (var name in new[] { "ProgressOuterFrame", "ProgressBack", "ProgressFill", "ProgressText", "BarFrame", "BarFill" })
        {
            var target = FindTransform(scene, name);
            if (target != null) UnityEngine.Object.DestroyImmediate(target.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static Canvas EnsureCanvas(UnityEngine.SceneManagement.Scene scene)
    {
        var existing = Find<Canvas>(scene, "CarvingV04Canvas");
        if (existing != null) return existing;
        var owner = new GameObject("CarvingV04Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = owner.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 70;
        var scaler = owner.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080f, 1920f); scaler.matchWidthOrHeight = .5f;
        return canvas;
    }

    private static RectTransform EnsureSafeArea(Transform parent)
    {
        var existing = parent.Find("SafeArea") as RectTransform;
        if (existing != null) return existing;
        var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect)).GetComponent<RectTransform>(); safe.SetParent(parent, false);
        safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero; return safe;
    }

    private static Image EnsureImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 size)
    {
        var existing = parent.Find(name)?.GetComponent<Image>();
        if (existing != null) return existing;
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>(); image.transform.SetParent(parent, false);
        image.sprite = sprite; image.color = Color.white; var rect = image.rectTransform; rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size; return image;
    }

    private static Text EnsureText(Transform parent, string name, Vector2 anchor, Vector2 size, int fontSize)
    {
        var existing = parent.Find(name)?.GetComponent<Text>(); if (existing != null) return existing;
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>(); text.transform.SetParent(parent, false);
        var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; return text;
    }

    private static Button EnsureButton(Transform parent, string name, Sprite sprite, string label, Vector2 anchor, Vector2 size)
    {
        var existing = parent.Find(name)?.GetComponent<Button>(); if (existing != null) return existing;
        var image = EnsureImage(parent, name, sprite, anchor, size); image.preserveAspect = true;
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var text = EnsureText(image.transform, "Label", new Vector2(.5f, .5f), size, 29); text.text = label; text.fontStyle = FontStyle.Bold; text.color = new Color(.22f, .15f, .09f, 1f);
        return button;
    }

    private static T Find<T>(UnityEngine.SceneManagement.Scene scene, string name) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault(component => component.name == name);
    private static Transform FindTransform(UnityEngine.SceneManagement.Scene scene, string name) => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).FirstOrDefault(component => component.name == name);
    private static Sprite Load(string root, string name) => AssetDatabase.LoadAssetAtPath<Sprite>(root + name);
    private static void Set(SerializedObject serialized, string property, UnityEngine.Object value) => serialized.FindProperty(property).objectReferenceValue = value;
    private static void Configure(string path, bool sliced)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter; if (importer == null) throw new InvalidOperationException("Missing v0.4 carving asset: " + path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096; importer.spriteBorder = sliced ? new Vector4(80f,80f,80f,80f) : Vector4.zero; importer.SaveAndReimport();
    }
}
}
#endif
