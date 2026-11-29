#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.Shared.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Editor
{
    /// <summary>
    /// Explicit one-time repair for the authored v0.4 layouts. Daily builders only
    /// validate these scenes and must not call this migration.
    /// </summary>
    public static class MobileLayoutRepair
    {
        private static readonly string[] ScenePaths =
        {
            "Assets/SceneModules/Home/Scenes/Home.unity",
            "Assets/SceneModules/Settings/Scenes/Settings.unity",
            "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity",
            "Assets/SceneModules/Order/Scenes/Order.unity",
            "Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity",
            "Assets/SceneModules/Design/Scenes/Design.unity",
            "Assets/SceneModules/Map/Scenes/Map.unity",
            "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
            "Assets/SceneModules/Carving/Scenes/Carving.unity",
            "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity",
            "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity",
            "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
            "Assets/SceneModules/Shop/Scenes/Shop.unity"
        };

        [MenuItem("InkStone/UI/Apply Mobile Layout Repair (One Time)")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                RepairPrefabs();
                foreach (var path in ScenePaths)
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    RepairScene(scene);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (setup.Any(item => item.isLoaded && !string.IsNullOrEmpty(item.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            }
        }

        public static void ApplyFromCommandLine() => Apply();

        internal static void RepairScene(Scene scene)
        {
            MobilePageLayoutRules.Apply(scene);
            if (scene.name == "Warehouse") ConfigureWarehouseScrollbar(scene);
            if (scene.name == "Shop") RemoveShopPlaceholders(scene);
            if (scene.name == "Carving") RemoveCarvingPlaceholders(scene);

            foreach (var layout in All<ResponsivePageLayout>(scene)) layout.Refresh();
            Canvas.ForceUpdateCanvases();
        }

        private static void RepairPrefabs()
        {
            RepairPrefab("Assets/Shared/UI/Prefabs/Slider.prefab", ConfigureSliderPrefab);
            RepairPrefab("Assets/SceneModules/Order/Prefabs/OrderCard.prefab", ConfigureOrderCardPrefab);
            RepairPrefab("Assets/Shared/UI/Resources/UI/StaminaPurchaseConfirmation.prefab", ConfigurePurchasePrefab);
            RepairPrefab("Assets/GameSystems/GameFlow/Unity/Resources/SettingsOverlayButton.prefab", ConfigureOverlayButtonPrefab);
        }

        private static void ConfigureSliderPrefab(GameObject owner)
        {
            var root = owner.GetComponent<RectTransform>();
            if (root == null) return;
            root.sizeDelta = new Vector2(MobilePageLayoutRules.PrimaryWidth, MobilePageLayoutRules.TouchHeight);
            var slider = owner.GetComponent<Slider>();
            if (slider?.handleRect == null) return;
            var area = slider.handleRect.parent as RectTransform;
            if (area != null) area.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 120f);
            slider.handleRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 64f);
        }

        private static void ConfigureOrderCardPrefab(GameObject owner)
        {
            var element = owner.GetComponent<LayoutElement>() ?? owner.AddComponent<LayoutElement>();
            element.minHeight = 360f;
            element.preferredHeight = 360f;
            var submit = owner.GetComponentsInChildren<Button>(true).FirstOrDefault(button => button.name == "SubmitButton");
            if (submit != null) ((RectTransform)submit.transform).sizeDelta = new Vector2(264f, 168f);
        }

        private static void ConfigurePurchasePrefab(GameObject owner)
        {
            var panel = owner.transform.Find("Panel") as RectTransform;
            if (panel == null) return;
            var confirm = panel.Find("ConfirmButton") as RectTransform;
            var cancel = panel.Find("CancelButton") as RectTransform;
            if (confirm != null) confirm.sizeDelta = new Vector2(MobilePageLayoutRules.PrimaryWidth, MobilePageLayoutRules.PrimaryHeight);
            if (cancel != null) cancel.sizeDelta = new Vector2(MobilePageLayoutRules.TouchHeight, MobilePageLayoutRules.TouchHeight);
        }

        private static void ConfigureOverlayButtonPrefab(GameObject owner)
        {
            var rect = owner.GetComponent<RectTransform>();
            if (rect != null) rect.sizeDelta = new Vector2(MobilePageLayoutRules.TouchHeight, MobilePageLayoutRules.TouchHeight);
        }

        private static void ConfigureWarehouseScrollbar(Scene scene)
        {
            var scrollbar = All<Scrollbar>(scene).FirstOrDefault(item => item.name == "InventoryScrollbar");
            if (scrollbar == null) return;
            var root = (RectTransform)scrollbar.transform;
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 144f);
            var rootImage = root.GetComponent<Image>();
            if (rootImage == null) return;

            var rail = root.Find("VisibleRail")?.GetComponent<Image>();
            if (rail == null)
            {
                var owner = new GameObject("VisibleRail", typeof(RectTransform), typeof(Image));
                owner.transform.SetParent(root, false);
                rail = owner.GetComponent<Image>();
            }

            rail.sprite = rootImage.sprite;
            rail.type = rootImage.type;
            rail.preserveAspect = rootImage.preserveAspect;
            rail.color = Color.white;
            rail.raycastTarget = false;
            var railRect = rail.rectTransform;
            railRect.anchorMin = new Vector2(.5f, 0f);
            railRect.anchorMax = new Vector2(.5f, 1f);
            railRect.pivot = new Vector2(.5f, .5f);
            railRect.sizeDelta = new Vector2(24f, 0f);
            railRect.anchoredPosition = Vector2.zero;
            rootImage.color = new Color(1f, 1f, 1f, .001f);
            rootImage.raycastTarget = true;
        }

        private static void RemoveShopPlaceholders(Scene scene)
        {
            DestroyNamed(scene, "RawStoneTab");
            DestroyNamed(scene, "ToolsTab");
        }

        private static void RemoveCarvingPlaceholders(Scene scene)
        {
            foreach (var transform in All<Transform>(scene).Where(item => item.name == "ConfirmButton").ToArray())
                if (transform.GetComponent<Button>() == null) Object.DestroyImmediate(transform.gameObject);
            foreach (var transform in All<Transform>(scene).Where(item => item.name == "ScoreLabel").ToArray())
                Object.DestroyImmediate(transform.gameObject);
        }

        private static void DestroyNamed(Scene scene, string name)
        {
            foreach (var transform in All<Transform>(scene).Where(item => item.name == name).ToArray())
                Object.DestroyImmediate(transform.gameObject);
        }

        private static void RepairPrefab(string path, Action<GameObject> repair)
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                repair(prefab);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }
}
#endif
