#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Quarry.Editor
{
/// <summary>Authors the minimal quarry overlay: stamina, return, feedback and the post-drop selection action.</summary>
public static class QuarryUiV04SceneAssetBuilder
{
    private const string ScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";
    private const string ReturnPath = "Assets/SceneModules/Quarry/Art/button_return_v04.png";
    private const string SelectionPath = "Assets/SceneModules/CraftPresentation/Art/UIv04/button_flag_action.png";

    [MenuItem("InkStone/Replace Quarry UI With v0.4")]
    public static void Replace()
    {
        Configure(ReturnPath); Configure(SelectionPath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindFirstObjectByType<QuarrySceneRoot>();
        if (root == null) throw new InvalidOperationException("QuarrySceneRoot is missing.");
        var completion = root.GetComponent<MiningCompletionActionView>() ?? root.gameObject.AddComponent<MiningCompletionActionView>();
        var canvas = Find<Canvas>(scene, "QuarryHudCanvas") ?? CreateCanvas();
        var safe = EnsureSafeArea(canvas.transform);
        var returnButton = EnsureButton(safe, "ReturnButton", Load(ReturnPath), "返回", new Vector2(.15f, .09f), new Vector2(205f, 92f));
        var selectButton = EnsureButton(safe, "OpenMaterialSelectionButton", Load(SelectionPath), "前往选料", new Vector2(.81f, .09f), new Vector2(260f, 108f));
        selectButton.gameObject.SetActive(false);
        completion.ConfigureAuthored(selectButton, selectButton.GetComponentInChildren<Text>(true));
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }

    private static Canvas CreateCanvas()
    {
        var owner = new GameObject("QuarryHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = owner.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var scaler = owner.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080f, 1920f); scaler.matchWidthOrHeight = .5f;
        return canvas;
    }

    private static RectTransform EnsureSafeArea(Transform parent)
    {
        var existing = parent.Find("SafeArea") as RectTransform; if (existing != null) return existing;
        var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect)).GetComponent<RectTransform>(); safe.SetParent(parent, false);
        safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero; return safe;
    }

    private static Button EnsureButton(Transform parent, string name, Sprite sprite, string label, Vector2 anchor, Vector2 size)
    {
        var existing = parent.Find(name)?.GetComponent<Button>(); if (existing != null) return existing;
        var image = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Image>(); image.transform.SetParent(parent, false);
        image.sprite = sprite; image.color = Color.white; image.preserveAspect = true;
        var rect = image.rectTransform; rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size;
        var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); text.transform.SetParent(image.transform, false);
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one; text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 29; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleCenter; text.color = new Color(.22f, .15f, .09f, 1f); text.text = label; text.raycastTarget = false;
        return image.GetComponent<Button>();
    }

    private static T Find<T>(UnityEngine.SceneManagement.Scene scene, string name) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault(component => component.name == name);
    private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static void Configure(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter; if (importer == null) throw new InvalidOperationException("Missing quarry v0.4 asset: " + path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096; importer.SaveAndReimport();
    }
}
}
#endif
