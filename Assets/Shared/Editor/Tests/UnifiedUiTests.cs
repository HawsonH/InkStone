using System.IO;
using System.Linq;
using InkStone.Shared.UI;
using InkStone.Global.Contracts.Navigation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.Editor.Tests
{
    public sealed class UnifiedUiTests
    {
        private static readonly string[] Pages = { "Home", "Settings", "Warehouse", "Order", "MaterialSelection", "Design", "Map", "Quarry", "Carving", "Polishing", "Waxing", "Settlement", "Shop" };
        private static string PathFor(string page) => "Assets/SceneModules/" + (page == "Polishing" || page == "Waxing" ? "PolishingWaxing" : page) + "/Scenes/" + page + ".unity";

        [Test]
        public void WarehouseInProgressLabel_FitsEnglishAfterThemeIsApplied()
        {
            var scene = EditorSceneManager.OpenScene(PathFor("Warehouse"));
            var label = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Text>(true))
                .Single(text => text.name == "Label" && text.transform.parent.name == "Category_InProgressInkstone");

            label.GetComponent<UiTextStyle>().Apply();
            label.text = "In Progress";
            var rect = label.rectTransform.rect;
            var settings = label.GetGenerationSettings(rect.size);
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            var width = label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text, settings) / label.pixelsPerUnit;

            Assert.That(width, Is.Positive.And.LessThanOrEqualTo(rect.width));
        }

        [TestCaseSource(nameof(Pages))]
        public void EveryPageHasSharedFontAndCenteredSafeContent(string page)
        {
            var scene = EditorSceneManager.OpenScene(PathFor(page));
            var layout = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ResponsivePageLayout>(true)).Single();
            Assert.That(layout.Content, Is.Not.Null);
            Assert.That(layout.Content.parent.GetComponent<SafeAreaRect>(), Is.Not.Null);
            Assert.That(layout.Content.sizeDelta.x, Is.LessThanOrEqualTo(1080));
            Assert.That(layout.Content.anchoredPosition.x, Is.Zero);
            var scaler = layout.GetComponent<CanvasScaler>();
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1080, 1920)));
            Assert.That(scaler.screenMatchMode, Is.EqualTo(CanvasScaler.ScreenMatchMode.Expand), scaler.name + ": " + JsonUtility.ToJson(scaler));
            foreach (var text in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Text>(true)))
            {
                Assert.That(text.font, Is.SameAs(UiTheme.SharedFont), page + "/" + text.name);
                Assert.That(text.resizeTextForBestFit, Is.False, text.name);
            }
            foreach (var camera in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)))
                Assert.That(camera.rect, Is.EqualTo(new Rect(0, 0, 1, 1)));
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var modules = all.SelectMany(t => t.GetComponents<MonoBehaviour>()).OfType<ISceneModule>().ToArray();
            Assert.That(modules, Has.Length.EqualTo(1), page + " must have exactly one module entry.");
            Assert.That(((MonoBehaviour)modules[0]).transform.parent, Is.Null, page + " entry must be a scene root.");
            foreach (var transform in all)
                Assert.That(transform.GetComponents<MonoBehaviour>().All(c => c != null), Is.True, page + "/" + transform.name + " has a missing script.");
            foreach (var safe in all.SelectMany(t => t.GetComponents<SafeAreaRect>()))
                Assert.That(safe.transform.parent.GetComponentInParent<SafeAreaRect>(), Is.Null, "Safe area must only be applied once.");
        }

        [TestCaseSource(nameof(Pages))]
        public void DailyValidationDoesNotWriteScenes(string page)
        {
            var path = PathFor(page);
            var before = File.ReadAllBytes(path);
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var count = UnityEngine.SceneManagement.SceneManager.sceneCount;
            Assert.That(UiMigrationGuard.ValidateIfMigrated(path), Is.True);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
            Assert.That(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), Is.EqualTo(active));
            Assert.That(UnityEngine.SceneManagement.SceneManager.sceneCount, Is.EqualTo(count));
        }

        [Test]
        public void ThemeAndReusableControlsAreAuthoredAndLicensed()
        {
            Assert.That(UiTheme.Current, Is.Not.Null);
            Assert.That(UiTheme.Current.Paper, Is.Not.Null);
            Assert.That(UiTheme.SharedFont.name, Is.EqualTo("SourceHanSansSC-Regular"));
            Assert.That(File.ReadAllText("Assets/Shared/UI/Fonts/LICENSE.txt"), Does.Contain("SIL OPEN FONT LICENSE"));
            foreach (var name in new[] { "BackButton", "PrimaryButton", "SecondaryButton", "InstructionPanel", "FeedbackPanel", "ProgressBar", "Slider", "Toggle", "ModalPanel" })
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Shared/UI/Prefabs/" + name + ".prefab"), Is.Not.Null, name);
        }

        [TestCase(800f, 800f)]
        [TestCase(1080f, 1080f)]
        [TestCase(1440f, 1080f)]
        public void ContentClampsWithoutChangingFontSize(float available, float expected)
        {
            var owner = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>(); safe.SetParent(owner.transform);
                safe.sizeDelta = new Vector2(available, 1920);
                var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>(); content.SetParent(safe);
                var layout = owner.AddComponent<ResponsivePageLayout>(); layout.Configure(safe, content);
                Assert.That(content.sizeDelta.x, Is.EqualTo(expected));
                Assert.That(content.anchoredPosition, Is.EqualTo(Vector2.zero));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void ResponsiveLayout_IgnoresSubPixelSafeAreaChanges()
        {
            var owner = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
                safe.SetParent(owner.transform);
                safe.sizeDelta = new Vector2(1080f, 1920f);
                var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(safe);
                var layout = owner.AddComponent<ResponsivePageLayout>();
                layout.Configure(safe, content);

                safe.sizeDelta = new Vector2(1080.001f, 1920.001f);
                layout.RefreshIfNeeded();

                Assert.That(content.sizeDelta.x, Is.EqualTo(1080f));
                Assert.That(content.anchoredPosition, Is.EqualTo(Vector2.zero));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void FilledSurfaceRetainsItsProgressAndHasDrawableSprite()
        {
            var owner = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            try
            {
                var image = owner.GetComponent<Image>();
                image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                image.type = Image.Type.Filled;
                image.fillAmount = .25f;
                owner.AddComponent<UiSurfaceStyle>().Configure(UiSurfaceRole.Fill);
                Assert.That(image.sprite, Is.Not.Null, "A sprite-less uGUI Image ignores fillAmount.");
                Assert.That(image.type, Is.EqualTo(Image.Type.Filled));
                Assert.That(image.fillAmount, Is.EqualTo(.25f));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void AuthoredControlsUseTheirPageAssetsWithoutUnifiedSurfaceOverrides()
        {
            AssertAuthoredSprite("Home", "SettingsButton", "Assets/SceneModules/Home/Art/UIv04/button_settings.png");
            AssertAuthoredSprite("Settings", "SaveButton", "Assets/SceneModules/Settings/Art/UIv04/button_save.png");
            AssertAuthoredSprite("Warehouse", "WarehousePanel", "Assets/SceneModules/Warehouse/Art/UIv04/warehouse_v04_panel.png");
            AssertAuthoredSprite("Order", "RecordsButton", "Assets/SceneModules/Order/Art/UIv04/button_records.png");
            AssertAuthoredSprite("MaterialSelection", "ConfirmButton", "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_enter_design.png");
            AssertAuthoredSprite("Design", "ConfirmButton", "Assets/SceneModules/Design/Art/UIv04/button_start.png");
            AssertAuthoredSprite("Map", "OpenMinesButton", "Assets/SceneModules/Map/Art/button_enter_v04.png");
            AssertAuthoredSprite("Quarry", "OpenMaterialSelectionButton", "Assets/SceneModules/CraftPresentation/Art/UIv04/button_flag_action.png");
            AssertAuthoredSprite("Carving", "ActionButton", "Assets/SceneModules/CraftPresentation/Art/UIv04/button_flag_action.png");
            AssertAuthoredSprite("Polishing", "ProgressTrack", "Assets/SceneModules/CraftPresentation/Art/UIv04/progress_arrow_horizontal.png");
            AssertAuthoredSprite("Waxing", "ProgressTrack", "Assets/SceneModules/CraftPresentation/Art/UIv04/progress_brush_vertical.png");
            AssertAuthoredSprite("Settlement", "SettlementPanel", "Assets/SceneModules/Settlement/Art/UIv04/results_main_panel.png");

            var settings = EditorSceneManager.OpenScene(PathFor("Settings"));
            Assert.That(settings.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Toggle>(true))
                .Any(toggle => toggle.name == "HapticsToggle"), Is.True);
        }

        private static void AssertAuthoredSprite(string page, string ownerName, string spritePath)
        {
            var scene = EditorSceneManager.OpenScene(PathFor(page));
            var image = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Image>(true))
                .FirstOrDefault(candidate => candidate.name == ownerName);
            Assert.That(image, Is.Not.Null, page + "/" + ownerName);
            Assert.That(image.sprite, Is.SameAs(AssetDatabase.LoadAssetAtPath<Sprite>(spritePath)), page + "/" + ownerName);
            var style = image.GetComponent<UiSurfaceStyle>();
            if (style != null)
            {
                var authored = image.sprite;
                style.Apply();
                Assert.That(image.sprite, Is.SameAs(authored), page + "/" + ownerName + " must retain its authored art at runtime.");
            }
        }

        [Test]
        public void SharedSliderHasIndependentTouchAreaAndVisibleHandleHeight()
        {
            var owner = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Shared/UI/Prefabs/Slider.prefab"));
            try
            {
                var slider = owner.GetComponent<Slider>();
                slider.value = .5f;
                Assert.That(MobilePageLayoutRules.PrimaryHeight, Is.EqualTo(192f));
                Assert.That(((RectTransform)slider.transform).rect.height, Is.GreaterThanOrEqualTo(144));
                Assert.That(slider.handleRect.rect.height, Is.EqualTo(96).Within(.01));
                Assert.That(slider.fillRect.parent, Is.Not.SameAs(slider.handleRect.parent));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TearDown]
        public void RestoreBootstrap()
        {
            SafeAreaRect.PreviewNormalizedArea = null;
            EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
        }
    }
}
