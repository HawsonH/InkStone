#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace InkStone.SceneModules.Shop.Editor
{
public static class ShopPageSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Shop/Scenes/Shop.unity";
    [MenuItem("InkStone/Build Shop Scene")]
    public static void Build()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        ConfigureArt();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("ShopPageSceneRoot").AddComponent<ShopPageSceneRoot>();
        var serialized = new SerializedObject(root);
        Set(serialized, "backgroundSprite", LoadSprite("Assets/SceneModules/Shop/Art/backgrounds/market_street_background.png"));
        Set(serialized, "panelSprite", LoadSprite("Assets/SceneModules/Shop/Art/frames/market_panel.png"));
        Set(serialized, "cardSprite", LoadSprite("Assets/SceneModules/Shop/Art/frames/card_back_left_upper.png"));
        Set(serialized, "merchantSprite", LoadSprite("Assets/SceneModules/Shop/Art/characters/market_merchant.png"));
        Set(serialized, "artCatalog", AssetDatabase.LoadAssetAtPath<Object>("Assets/GameContent/Config/ArtSpriteCatalog.asset"));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        SceneModuleViewport.EnsureCamera(scene);
        EditorSceneManager.SaveScene(scene, ScenePath); EnsureBuildSettings(); AssetDatabase.SaveAssets();
    }
    private static void ConfigureArt()
    {
        foreach (var path in Directory.GetFiles("Assets/SceneModules/Shop/Art", "*.png", SearchOption.AllDirectories))
        {
            var assetPath = path.Replace('\\', '/'); var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.maxTextureSize = assetPath.Contains("backgrounds") || assetPath.Contains("characters") ? 2048 : 1024; importer.SaveAndReimport();
        }
    }
    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static void Set(SerializedObject source, string property, Object value) => source.FindProperty(property).objectReferenceValue = value;
    private static void EnsureBuildSettings() { var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); if (!scenes.Exists(scene => scene.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
}
}
#endif
