#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.GameContent.Art.Editor;
using InkStone.SceneModules.CraftPresentation;
using InkStone.SceneModules.Design;
using InkStone.SceneModules.Map;
using InkStone.SceneModules.Map.Editor;
using InkStone.SceneModules.Quarry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Editor
{
    /// <summary>Idempotent repair for authored craft scenes. It never rebuilds UI layouts.</summary>
    public static class CraftPresentationRepair
    {
        private const string MapScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";
        private const string QuarryScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";
        private const string DesignScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";
        private const string SpriteMaterialPath = "Assets/SceneModules/CraftPresentation/Art/Materials/HandmakeSpriteUnlit.mat";

        [MenuItem("InkStone/Repair/Craft Presentation")]
        public static void Repair()
        {
            RepairMap();
            RepairQuarry();
            RepairDesign();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("InkStone craft presentation repair completed.");
        }

        public static void RepairForBatchMode() => Repair();

        private static void RepairMap()
        {
            MapSceneAssetBuilder.RepairForLegacyPresentation();
        }

        private static void RepairQuarry()
        {
            LocationCatalogAssetBuilder.Provision();
            var catalog = AssetDatabase.LoadAssetAtPath<LocationCatalog>(LocationCatalogAssetBuilder.CatalogPath);
            var defaultLocation = catalog?.Locations.FirstOrDefault();
            var assets = defaultLocation?.Assets;
            var scene = EditorSceneManager.OpenScene(QuarryScenePath, OpenSceneMode.Single);
            var background = FindInScene(scene, "Background")?.GetComponent<SpriteRenderer>();
            var stone = FindInScene(scene, "Stone")?.GetComponent<SpriteRenderer>();
            var controller = scene.GetRootGameObjects()
                .SelectMany(owner => owner.GetComponentsInChildren<QuarrySceneRoot>(true))
                .SingleOrDefault();
            var camera = scene.GetRootGameObjects()
                .SelectMany(owner => owner.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(candidate => candidate.CompareTag("MainCamera"));
            if (catalog == null || assets == null || assets.Background == null || assets.Stone == null ||
                background == null || stone == null || controller == null || camera == null)
            {
                throw new InvalidOperationException("Quarry scene is missing LocationCatalog, its default assets, background, stone, camera, or QuarrySceneRoot.");
            }

            background.sprite = assets.Background;
            background.color = Color.white;
            background.sortingOrder = -100;
            stone.sprite = assets.Stone;
            var serializedController = new SerializedObject(controller);
            serializedController.FindProperty("locationCatalog").objectReferenceValue = catalog;
            serializedController.FindProperty("backgroundRenderer").objectReferenceValue = background;
            serializedController.FindProperty("quarryBackground").objectReferenceValue = assets.Background;
            serializedController.FindProperty("presentationCamera").objectReferenceValue = camera;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void RepairDesign()
        {
            var scene = EditorSceneManager.OpenScene(DesignScenePath, OpenSceneMode.Single);
            foreach (var sheet in scene.GetRootGameObjects()
                         .SelectMany(owner => owner.GetComponentsInChildren<DesignDrawingSheet>(true)))
            {
                sheet.NormalizePresentation();
                EditorUtility.SetDirty(sheet);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject FindInScene(Scene scene, string objectName)
        {
            return scene.GetRootGameObjects()
                .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
                .Select(transform => transform.gameObject)
                .FirstOrDefault(candidate => candidate.name == objectName);
        }

        private static void ClearReference(SerializedObject target, string name)
        {
            var property = target.FindProperty(name);
            if (property != null)
            {
                property.objectReferenceValue = null;
            }
        }

        private static void ClearArray(SerializedObject target, string name)
        {
            var property = target.FindProperty(name);
            if (property != null && property.isArray)
            {
                property.ClearArray();
            }
        }
    }
}
#endif
