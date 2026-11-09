#if UNITY_EDITOR
using System;
using InkStone.SceneModules.CraftPresentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.CraftPresentation.Editor
{
    /// <summary>Installs the authored tool sprites without rebuilding scene layout.</summary>
    public static class GeneratedCraftToolArtInstaller
    {
        private const string SharedToolArtRoot = "Assets/SceneModules/CraftPresentation/Art/Tools/";
        private const string WorkbenchPrefabPath = "Assets/SceneModules/Carving/Prefabs/HandmakeWorkbench.prefab";
        private const string PolishingScenePath = "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity";
        private const string WaxingScenePath = "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity";

        [MenuItem("InkStone/Repair Generated Process Tool Art")]
        public static void Repair()
        {
            ConfigureTool("carving_chisel.png");
            ConfigureTool("polishing_stone.png");
            ConfigureTool("wax_cloth.png");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var carving = LoadSprite("carving_chisel.png");
            var polishing = LoadSprite("polishing_stone.png");
            var waxing = LoadSprite("wax_cloth.png");
            if (carving == null || polishing == null || waxing == null)
                throw new InvalidOperationException("Generated process tool art failed to import.");

            BindWorkbenchPrefab(carving, polishing, waxing);
            BindScratchTool(PolishingScenePath, polishing);
            BindScratchTool(WaxingScenePath, waxing);
            AssetDatabase.SaveAssets();
        }

        private static void BindWorkbenchPrefab(Sprite carving, Sprite polishing, Sprite waxing)
        {
            var contents = PrefabUtility.LoadPrefabContents(WorkbenchPrefabPath);
            try
            {
                var pointer = contents.GetComponentInChildren<WorkbenchToolPointer>(true);
                if (pointer == null)
                    throw new InvalidOperationException("HandmakeWorkbench has no WorkbenchToolPointer.");

                var serialized = new SerializedObject(pointer);
                serialized.FindProperty("carvingTool").objectReferenceValue = carving;
                serialized.FindProperty("polishingTool").objectReferenceValue = polishing;
                serialized.FindProperty("waxingTool").objectReferenceValue = waxing;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, WorkbenchPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void BindScratchTool(string scenePath, Sprite sprite)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Image target = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    if (image.name != "FollowingTool") continue;
                    target = image;
                    break;
                }
                if (target != null) break;
            }

            if (target == null)
                throw new InvalidOperationException("Missing FollowingTool in " + scenePath + ".");

            target.sprite = sprite;
            target.preserveAspect = true;
            target.raycastTarget = false;
            target.color = Color.white;
            EditorUtility.SetDirty(target);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Sprite LoadSprite(string fileName) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(SharedToolArtRoot + fileName);

        private static void ConfigureTool(string fileName)
        {
            var path = SharedToolArtRoot + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing generated tool art: " + path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }
}
#endif
