#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.GameContent.Art.Editor;
using InkStone.GameSystems.GameFlow.Unity;
using InkStone.SceneModules.Quarry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkStone.Editor
{

/// <summary>Idempotently wires the one location source into composition and quarry presentation.</summary>
public static class LocationCompositionRepair
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private const string QuarryScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";

    [MenuItem("InkStone/Repair/Location Composition")]
    public static void Repair()
    {
        LocationCatalogAssetBuilder.Provision();
        var catalog = AssetDatabase.LoadAssetAtPath<LocationCatalog>(LocationCatalogAssetBuilder.CatalogPath);
        Debug.Log(
            $"Loaded LocationCatalog: managedNull={ReferenceEquals(catalog, null)}, unityNull={catalog == null}, " +
            $"path='{AssetDatabase.GetAssetPath(catalog)}'.",
            catalog);
        if (catalog == null || catalog.Locations.Count == 0)
        {
            throw new InvalidOperationException("LocationCatalog must contain at least one location before composition repair.");
        }

        RepairBootstrap(catalog);
        RepairQuarry(catalog, catalog.Locations[0]);
        AssetDatabase.SaveAssets();
        Debug.Log("Location composition references repaired.", catalog);
    }

    public static void RepairForBatchMode() => Repair();

    private static void RepairBootstrap(LocationCatalog catalog)
    {
        var scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
        var installer = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<GameFlowInstaller>(true))
            .SingleOrDefault();
        if (installer == null) throw new InvalidOperationException("Bootstrap is missing GameFlowInstaller.");

        var serializedInstaller = new SerializedObject(installer);
        SetReferenceIfMissing(serializedInstaller, "_locationCatalog", catalog);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void RepairQuarry(LocationCatalog catalog, LocationCatalogEntry defaultLocation)
    {
        var scene = EditorSceneManager.OpenScene(QuarryScenePath, OpenSceneMode.Single);
        var controller = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<QuarrySceneRoot>(true))
            .SingleOrDefault();
        var background = FindInScene(scene, "Background")?.GetComponent<SpriteRenderer>();
        var stone = FindInScene(scene, "Stone")?.GetComponent<SpriteRenderer>();
        var camera = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(candidate => candidate.CompareTag("MainCamera"));
        var siteAssets = defaultLocation?.Assets;
        if (controller == null || background == null || stone == null || camera == null ||
            siteAssets == null || siteAssets.Background == null || siteAssets.Stone == null)
        {
            throw new InvalidOperationException(
                "Quarry is missing required presentation references or default location assets. " +
                $"controller={controller != null}, background={background != null}, stone={stone != null}, " +
                $"camera={camera != null}, locationAssets={siteAssets != null}, " +
                $"siteBackground={siteAssets?.Background != null}, siteStone={siteAssets?.Stone != null}.");
        }

        // Editor preview may display the default real location, while runtime still resolves by Request.LocationId.
        background.sprite = siteAssets.Background;
        background.color = Color.white;
        stone.sprite = siteAssets.Stone;
        stone.color = Color.white;

        var serializedController = new SerializedObject(controller);
        SetReferenceIfMissing(serializedController, "locationCatalog", catalog);
        SetReferenceIfMissing(serializedController, "backgroundRenderer", background);
        SetReferenceIfMissing(serializedController, "quarryBackground", siteAssets.Background);
        SetReferenceIfMissing(serializedController, "presentationCamera", camera);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject FindInScene(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
        .Select(transform => transform.gameObject)
        .FirstOrDefault(candidate => candidate.name == name);

    private static void SetReferenceIfMissing(SerializedObject target, string propertyName, UnityEngine.Object value)
    {
        target.Update();
        var property = target.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException($"Serialized property '{propertyName}' was not found on {target.targetObject.name}.");
        }

        if (property.objectReferenceValue != null) return;

        property.objectReferenceValue = value;
        target.ApplyModifiedPropertiesWithoutUndo();
        target.Update();
        if (property.objectReferenceValue != value)
        {
            throw new InvalidOperationException($"Could not serialize '{propertyName}' on {target.targetObject.name}.");
        }

        EditorUtility.SetDirty(target.targetObject);
    }
}
}
#endif
