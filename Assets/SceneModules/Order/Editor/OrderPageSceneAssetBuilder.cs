#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace InkStone.SceneModules.Order.Editor
{
public static class OrderPageSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";
    [MenuItem("InkStone/Build Order Scene")]
    public static void Build()
    {
        ConfigureArt();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("OrderPageSceneRoot").AddComponent<OrderPageSceneRoot>();
        var serialized = new SerializedObject(root);
        Set(serialized, "backgroundSprite", LoadSprite("Assets/SceneModules/Order/Art/backgrounds/order_workshop_background.png"));
        Set(serialized, "panelSprite", LoadSprite("Assets/SceneModules/Order/Art/frames/accepted_order_card.png"));
        Set(serialized, "orderCardSprite", LoadSprite("Assets/SceneModules/Order/Art/frames/order_card_1.png"));
        Set(serialized, "artCatalog", AssetDatabase.LoadAssetAtPath<Object>("Assets/GameContent/Config/ArtSpriteCatalog.asset"));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        EditorSceneManager.SaveScene(scene, ScenePath); EnsureBuildSettings(); AssetDatabase.SaveAssets();
    }
    private static void ConfigureArt()
    {
        foreach (var path in Directory.GetFiles("Assets/SceneModules/Order/Art", "*.png", SearchOption.AllDirectories))
        {
            var assetPath = path.Replace('\\', '/'); var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.maxTextureSize = assetPath.Contains("backgrounds") ? 2048 : 1024; importer.SaveAndReimport();
        }
    }
    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    private static void Set(SerializedObject source, string property, Object value) => source.FindProperty(property).objectReferenceValue = value;
    private static void EnsureBuildSettings() { var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); if (!scenes.Exists(scene => scene.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
}
}
#endif
