#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.MaterialSelection.Editor
{
    public static class MaterialSelectionStoneSelectionSceneBuilder
    {
        private const string ScenePath = "Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity";
        private const string ItemPrefabPath = "Assets/SceneModules/MaterialSelection/Prefabs/EllipticalStoneCarouselItem.prefab";
        private const string DescriptionCatalogPath = "Assets/SceneModules/MaterialSelection/Data/MaterialSelectionStoneDescriptions.asset";
        private const string ArtCatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";
        private const string BackgroundPath = "Assets/SceneModules/MaterialSelection/Art/StoneSelection/workshop_background.png";
        private const string PanelPath = "Assets/SceneModules/MaterialSelection/Art/StoneSelection/main_stone_selection_panel.png";
        private const string ReturnPath = "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_return.png";
        private const string ConfirmPath = "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_enter_design.png";
        private const string ContinuePath = "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_continue.png";

        [MenuItem("InkStone/Replace/Material Selection With Stone Selection UI")]
        public static void ReplaceWithStoneSelectionUi()
        {
            EnsureArtworkImported();
            var scene = OpenOrCreateScene();
            var root = EnsureModuleRoot(scene);
            var canvas = EnsureCanvas(scene);
            RemoveCurrentPage(canvas.transform);
            BuildPage(canvas.transform, root);
            EnsureEventSystem();
            SceneModuleViewport.EnsureCamera(scene);
            RegisterBuildScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("InkStone/Repair/Material Selection Scene")]
        public static void Repair()
        {
            if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
            EnsureArtworkImported();
            var scene = OpenOrCreateScene();
            var root = EnsureModuleRoot(scene);
            var canvas = EnsureCanvas(scene);
            var page = canvas.transform.Find("SafeArea/StoneSelectionUI");
            if (page == null)
            {
                BuildPage(canvas.transform, root);
            }
            else
            {
                BindExisting(root, page);
            }

            EnsureEventSystem();
            SceneModuleViewport.EnsureCamera(scene);
            RegisterBuildScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("InkStone/Build Material Selection Scene")]
        public static void Build() => Repair();

        public static void ReplaceWithStoneSelectionUiFromCommandLine() => ReplaceWithStoneSelectionUi();
        public static void RepairFromCommandLine() => Repair();

        private static Scene OpenOrCreateScene()
        {
            if (File.Exists(ScenePath)) return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return scene;
        }

        private static MaterialSelectionSceneRoot EnsureModuleRoot(Scene scene)
        {
            var roots = scene.GetRootGameObjects()
                .SelectMany(owner => owner.GetComponentsInChildren<MaterialSelectionSceneRoot>(true))
                .ToArray();
            if (roots.Length > 1)
                throw new InvalidOperationException("MaterialSelection scene must contain exactly one module root.");
            if (roots.Length == 1)
            {
                var root = roots[0];
                root.transform.SetParent(null, true);
                root.name = "MaterialSelectionSceneRoot";
                return root;
            }

            return new GameObject("MaterialSelectionSceneRoot", typeof(MaterialSelectionSceneRoot))
                .GetComponent<MaterialSelectionSceneRoot>();
        }

        private static Canvas EnsureCanvas(Scene scene)
        {
            var canvas = scene.GetRootGameObjects()
                .SelectMany(owner => owner.GetComponentsInChildren<Canvas>(true))
                .FirstOrDefault(candidate => candidate.name == "PortraitCanvas");
            if (canvas == null)
            {
                var owner = new GameObject("PortraitCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = owner.GetComponent<Canvas>();
            }

            canvas.name = "PortraitCanvas";
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void RemoveCurrentPage(Transform canvas)
        {
            for (var index = canvas.childCount - 1; index >= 0; index--)
                UnityEngine.Object.DestroyImmediate(canvas.GetChild(index).gameObject);
        }

        private static void BuildPage(Transform canvas, MaterialSelectionSceneRoot root)
        {
            var background = CreateImage(canvas, "Background", Load(BackgroundPath), Color.white);
            Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            background.preserveAspect = true;
            background.raycastTarget = false;
            background.gameObject.AddComponent<FullscreenCoverImage>();

            var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect)).GetComponent<RectTransform>();
            safe.SetParent(canvas, false);
            Stretch(safe, Vector2.zero, Vector2.zero);

            var page = new GameObject("StoneSelectionUI", typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(safe, false);
            Stretch(page, Vector2.zero, Vector2.zero);

            var title = CreateText(page, "Title", "选石", 48, TextAnchor.MiddleCenter, new Color(.16f, .10f, .065f));
            Anchor(title.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -100f), new Vector2(360f, 72f));

            var orbitSurface = CreateImage(page, "StoneOrbit", null, new Color(1f, 1f, 1f, .003f));
            Anchor(orbitSurface.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -438f), new Vector2(1000f, 630f));
            orbitSurface.raycastTarget = true;
            var carousel = orbitSurface.gameObject.AddComponent<EllipticalStoneCarousel>();
            var prefab = BuildItemPrefab();
            var itemViews = new EllipticalStoneCarouselItemView[5];
            for (var index = 0; index < itemViews.Length; index++)
            {
                var instance = PrefabUtility.InstantiatePrefab(prefab.gameObject, orbitSurface.transform) as GameObject;
                instance.name = $"OrbitStone_{index + 1:D2}";
                itemViews[index] = instance.GetComponent<EllipticalStoneCarouselItemView>();
            }
            SetReferenceArray(carousel, "itemViews", itemViews);

            var panel = CreateImage(page, "StoneIntroductionPanel", Load(PanelPath), Color.white);
            Anchor(panel.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -1080f), new Vector2(900f, 375f));
            panel.preserveAspect = true;
            panel.raycastTarget = false;

            var name = CreateText(panel.transform, "SelectedName", string.Empty, 36, TextAnchor.MiddleLeft, new Color(.18f, .105f, .06f));
            Anchor(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(118f, -70f), new Vector2(664f, 58f));
            var quality = CreateText(panel.transform, "SelectedQuality", string.Empty, 28, TextAnchor.MiddleLeft, new Color(.27f, .18f, .10f));
            Anchor(quality.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(118f, -130f), new Vector2(664f, 44f));
            var score = CreateText(panel.transform, "SelectedScore", string.Empty, 28, TextAnchor.MiddleLeft, new Color(.27f, .18f, .10f));
            Anchor(score.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(118f, -177f), new Vector2(664f, 44f));
            var description = CreateText(panel.transform, "SelectedDescription", string.Empty, 26, TextAnchor.UpperLeft, new Color(.23f, .14f, .075f));
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.verticalOverflow = VerticalWrapMode.Truncate;
            Anchor(description.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(118f, 52f), new Vector2(-236f, 110f));

            var feedback = CreateText(page, "Feedback", string.Empty, 21, TextAnchor.MiddleCenter, new Color(.58f, .12f, .1f));
            Anchor(feedback.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 285f), new Vector2(900f, 42f));

            var back = CreateButton(page, "BackButton", Load(ReturnPath), "返回", new Vector2(.19f, 0f), new Vector2(240f, 89f));
            Anchor(back.GetComponent<RectTransform>(), new Vector2(.19f, 0f), new Vector2(.19f, 0f), new Vector2(0f, 136f), new Vector2(240f, 89f));
            var confirm = CreateButton(page, "ConfirmButton", Load(ConfirmPath), "进入设计", new Vector2(.5f, 0f), new Vector2(240f, 89f));
            Anchor(confirm.GetComponent<RectTransform>(), new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 136f), new Vector2(240f, 89f));
            var resume = CreateButton(page, "ContinueButton", Load(ContinuePath), "继续加工", new Vector2(.81f, 0f), new Vector2(240f, 89f));
            Anchor(resume.GetComponent<RectTransform>(), new Vector2(.81f, 0f), new Vector2(.81f, 0f), new Vector2(0f, 136f), new Vector2(240f, 89f));

            Bind(root, carousel, name, quality, score, description, feedback, confirm, back, resume);
        }

        private static void BindExisting(MaterialSelectionSceneRoot root, Transform page)
        {
            var carousel = page.GetComponentInChildren<EllipticalStoneCarousel>(true);
            var texts = page.GetComponentsInChildren<Text>(true);
            var buttons = page.GetComponentsInChildren<Button>(true);
            Bind(
                root,
                carousel,
                texts.SingleOrDefault(text => text.name == "SelectedName"),
                texts.SingleOrDefault(text => text.name == "SelectedQuality"),
                texts.SingleOrDefault(text => text.name == "SelectedScore"),
                texts.SingleOrDefault(text => text.name == "SelectedDescription"),
                texts.SingleOrDefault(text => text.name == "Feedback"),
                buttons.SingleOrDefault(button => button.name == "ConfirmButton"),
                buttons.SingleOrDefault(button => button.name == "BackButton"),
                buttons.SingleOrDefault(button => button.name == "ContinueButton"));
        }

        private static EllipticalStoneCarouselItemView BuildItemPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPrefabPath);
            if (existing != null) return existing.GetComponent<EllipticalStoneCarouselItemView>();

            Directory.CreateDirectory(Path.GetDirectoryName(ItemPrefabPath));
            var item = CreateImage(null, "EllipticalStoneCarouselItem", null, new Color(1f, 1f, 1f, .003f));
            item.rectTransform.sizeDelta = new Vector2(350f, 350f);
            item.raycastTarget = true;
            var button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = item;
            var group = item.gameObject.AddComponent<CanvasGroup>();
            var image = CreateImage(item.transform, "StoneImage", null, Color.white);
            Anchor(image.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(260f, 260f));
            image.preserveAspect = true;
            image.raycastTarget = false;
            var view = item.gameObject.AddComponent<EllipticalStoneCarouselItemView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("stoneImage").objectReferenceValue = image;
            serialized.FindProperty("canvasGroup").objectReferenceValue = group;
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(item.gameObject, ItemPrefabPath);
            UnityEngine.Object.DestroyImmediate(item.gameObject);
            return prefab.GetComponent<EllipticalStoneCarouselItemView>();
        }

        private static void Bind(
            MaterialSelectionSceneRoot root,
            EllipticalStoneCarousel carousel,
            Text name,
            Text quality,
            Text score,
            Text description,
            Text feedback,
            Button confirm,
            Button back,
            Button resume)
        {
            var serialized = new SerializedObject(root);
            serialized.FindProperty("stoneCarousel").objectReferenceValue = carousel;
            serialized.FindProperty("selectedName").objectReferenceValue = name;
            serialized.FindProperty("selectedQuality").objectReferenceValue = quality;
            serialized.FindProperty("selectedScore").objectReferenceValue = score;
            serialized.FindProperty("selectedDescription").objectReferenceValue = description;
            serialized.FindProperty("feedbackText").objectReferenceValue = feedback;
            serialized.FindProperty("confirmButton").objectReferenceValue = confirm;
            serialized.FindProperty("backButton").objectReferenceValue = back;
            serialized.FindProperty("continueButton").objectReferenceValue = resume;
            serialized.FindProperty("artCatalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(ArtCatalogPath);
            serialized.FindProperty("descriptionCatalog").objectReferenceValue = EnsureDescriptionCatalog();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MaterialSelectionStoneDescriptionCatalog EnsureDescriptionCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MaterialSelectionStoneDescriptionCatalog>(DescriptionCatalogPath);
            if (catalog != null) return catalog;
            Directory.CreateDirectory(Path.GetDirectoryName(DescriptionCatalogPath));
            catalog = ScriptableObject.CreateInstance<MaterialSelectionStoneDescriptionCatalog>();
            AssetDatabase.CreateAsset(catalog, DescriptionCatalogPath);
            return catalog;
        }

        private static void EnsureArtworkImported()
        {
            foreach (var path in new[] { BackgroundPath, PanelPath, ReturnPath, ConfirmPath, ContinuePath })
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException($"Missing MaterialSelection artwork: {path}");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                foreach (var platform in new[] { "Standalone", "Android" })
                {
                    var settings = importer.GetPlatformTextureSettings(platform);
                    settings.name = platform;
                    settings.overridden = true;
                    settings.maxTextureSize = 4096;
                    settings.textureCompression = TextureImporterCompression.Uncompressed;
                    settings.crunchedCompression = false;
                    importer.SetPlatformTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static void RegisterBuildScene()
        {
            if (EditorBuildSettings.scenes.Any(scene => scene.path == ScenePath)) return;
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true))
                .ToArray();
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int size, TextAnchor alignment, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, Sprite sprite, string label, Vector2 anchor, Vector2 size)
        {
            var image = CreateImage(parent, name, sprite, Color.white);
            image.preserveAspect = true;
            image.raycastTarget = true;
            Anchor(image.rectTransform, anchor, anchor, Vector2.zero, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = CreateText(image.transform, "Label", label, 23, TextAnchor.MiddleCenter, new Color(.17f, .10f, .06f));
            Stretch(text.rectTransform, new Vector2(44f, 12f), new Vector2(-44f, -12f));
            return button;
        }

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static void SetReferenceArray<T>(UnityEngine.Object owner, string propertyName, T[] values) where T : UnityEngine.Object
        {
            var serialized = new SerializedObject(owner);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++) property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = (min + max) * .5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
#endif
