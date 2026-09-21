#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace InkStone.SceneModules.Warehouse.Editor
{
public static class WarehouseSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";

    [MenuItem("InkStone/Build Warehouse Scene")]
    public static void Build()
    {
        ConfigureArt();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("WarehouseSceneRoot").AddComponent<WarehouseSceneRoot>();
        var serialized = new SerializedObject(root);
        Set(serialized, "backgroundSprite", LoadSprite("Assets/SceneModules/Warehouse/Art/backgrounds/warehouse_storage_background.png"));
        Set(serialized, "panelSprite", LoadSprite("Assets/SceneModules/Warehouse/Art/frames/warehouse_panel.png"));
        Set(serialized, "slotSprite", LoadSprite("Assets/SceneModules/Warehouse/Art/frames/inventory_slot.png"));
        Set(serialized, "openIconSprite", LoadSprite("Assets/SceneModules/Warehouse/Art/icons/icon_open.png"));
        Set(serialized, "artCatalog", AssetDatabase.LoadAssetAtPath<Object>("Assets/GameContent/Config/ArtSpriteCatalog.asset"));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureArt()
    {
        foreach (var path in Directory.GetFiles("Assets/SceneModules/Warehouse/Art", "*.png", SearchOption.AllDirectories))
        {
            var assetPath = path.Replace('\\', '/');
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = assetPath.Contains("backgrounds") || assetPath.Contains("warehouse_panel") ? 2048 : 1024;
            importer.SaveAndReimport();
        }

        ConfigureFallback("Assets/GameContent/Art/Fallbacks/RawStone.png");
        ConfigureFallback("Assets/GameContent/Art/Fallbacks/InProgress.png");
    }

    private static void ConfigureFallback(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
    }

    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static void Set(SerializedObject source, string property, Object value) => source.FindProperty(property).objectReferenceValue = value;
    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
}
#endif