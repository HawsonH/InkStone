#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home.Editor
{
    /// <summary>
    /// Creates the portrait Home scene from the approved Art assets and binds its retained
    /// navigation controls to <see cref="HomeSceneRoot"/>.
    /// </summary>
    public static class HomeSceneAssetBuilder
    {
        public const string ScenePath = "Assets/SceneModules/Home/Scenes/Home.unity";

        private const string ArtPath = "Assets/SceneModules/Home/Art/";
        private const string V04ArtPath = ArtPath + "UIv04/";
        private const string V04BackgroundPath = V04ArtPath + "home_v04_background.png";
        private const string V04MoneyPath = V04ArtPath + "status_money.png";
        private const string V04StaminaPath = V04ArtPath + "status_stamina.png";
        private const string V04OrdersPath = V04ArtPath + "button_orders.png";
        private const string V04SettingsPath = V04ArtPath + "button_settings.png";
        private const string V04MapCardPath = V04ArtPath + "card_map.png";
        private const string V04WorkshopCardPath = V04ArtPath + "card_workshop.png";
        private const string V04WarehouseCardPath = V04ArtPath + "card_warehouse.png";

        [MenuItem("InkStone/Home/Replace With UI v0.4")]
        public static void ReplaceWithUiV04()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            ConfigureV04Art();
            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = UnityEngine.Object.FindFirstObjectByType<HomeSceneRoot>() ??
                new GameObject("HomeSceneRoot").AddComponent<HomeSceneRoot>();

            RemoveLegacyCanvas(root.transform);
            var layout = AuthorV04Layout(CreateV04Canvas().transform);
            BindHomeRoot(
                root,
                layout.SettingsButton,
                layout.WarehouseButton,
                layout.OrderButton,
                layout.MapButton,
                layout.WorkshopButton,
                layout.MoneyValue,
                layout.StaminaValue,
                layout.StaminaStatus);
            EnsureEventSystem();
            SceneModuleViewport.EnsureCamera(scene);
            SceneModuleViewport.EnsureCover(scene, "Background");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Home UI v0.4 layout replaced and scene references are wired.");
        }

        public static void ReplaceWithUiV04FromCommandLine() => ReplaceWithUiV04();

        [MenuItem("InkStone/Home/Repair Authored UI References")]
        public static void Build()
        {
            if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath))
            {
                RepairStaminaPurchaseReferences();
                return;
            }
            ConfigureV04Art();
            if (!File.Exists(ScenePath))
            {
                throw new FileNotFoundException(
                    "Home scene does not exist. Run Replace With UI v0.4 first.",
                    ScenePath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = UnityEngine.Object.FindFirstObjectByType<HomeSceneRoot>()
                ?? throw new InvalidOperationException("HomeSceneRoot is missing.");
            var canvas = GameObject.Find("HomeCanvas")?.GetComponent<Canvas>()
                ?? throw new InvalidOperationException(
                    "HomeCanvas is missing. Run Replace With UI v0.4 first.");
            var layout = ReadV04Layout(canvas.transform);
            BindHomeRoot(
                root,
                layout.SettingsButton,
                layout.WarehouseButton,
                layout.OrderButton,
                layout.MapButton,
                layout.WorkshopButton,
                layout.MoneyValue,
                layout.StaminaValue,
                layout.StaminaStatus);
            EnsureEventSystem();
            SceneModuleViewport.EnsureCamera(scene);
            SceneModuleViewport.EnsureCover(scene, "Background");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Home UI v0.4 references were repaired without changing authored layout.");
        }

        public static void BuildFromCommandLine() => Build();

        [MenuItem("InkStone/Home/Repair Stamina Purchase References")]
        public static void RepairStaminaPurchaseReferences()
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (RepairStaminaPurchaseBindings(scene))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                ValidateStaminaPurchaseBindings(scene);
                Debug.Log("Home stamina purchase references repaired without changing layout.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            }
        }

        private static bool RepairStaminaPurchaseBindings(Scene scene)
        {
            var root = scene.GetRootGameObjects().SelectMany(owner => owner.GetComponentsInChildren<HomeSceneRoot>(true)).Single();
            var canvas = scene.GetRootGameObjects().SelectMany(owner => owner.GetComponentsInChildren<Canvas>(true))
                .Single(item => item.name == "HomeCanvas");
            var status = canvas.GetComponentsInChildren<StaminaStatusView>(true).Single();
            var image = status.GetComponent<Image>();
            var button = status.GetComponent<Button>();
            var changed = false;
            if (button == null)
            {
                button = status.gameObject.AddComponent<Button>();
                changed = true;
            }
            if (button.targetGraphic != image)
            {
                button.targetGraphic = image;
                EditorUtility.SetDirty(button);
                changed = true;
            }
            if (!image.raycastTarget)
            {
                image.raycastTarget = true;
                EditorUtility.SetDirty(image);
                changed = true;
            }
            foreach (var graphic in status.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic == image || !graphic.raycastTarget) continue;
                graphic.raycastTarget = false;
                EditorUtility.SetDirty(graphic);
                changed = true;
            }
            var dialog = canvas.GetComponentsInChildren<StaminaPurchaseConfirmationView>(true).SingleOrDefault();
            if (dialog == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Shared/UI/Resources/UI/StaminaPurchaseConfirmation.prefab");
                var owner = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
                owner.SetActive(false);
                dialog = owner.GetComponent<StaminaPurchaseConfirmationView>();
                changed = true;
            }
            var serialized = new SerializedObject(root);
            changed |= BindReference(serialized, "staminaStatusView", status);
            changed |= BindReference(serialized, "staminaButton", button);
            changed |= BindReference(serialized, "staminaPurchaseDialog", dialog);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        private static bool BindReference(SerializedObject owner, string property, UnityEngine.Object value)
        {
            var reference = owner.FindProperty(property);
            if (reference.objectReferenceValue == value) return false;
            reference.objectReferenceValue = value;
            return true;
        }

        private static void ValidateStaminaPurchaseBindings(Scene scene)
        {
            var root = scene.GetRootGameObjects().SelectMany(owner => owner.GetComponentsInChildren<HomeSceneRoot>(true)).Single();
            var serialized = new SerializedObject(root);
            var button = serialized.FindProperty("staminaButton").objectReferenceValue as Button;
            var dialog = serialized.FindProperty("staminaPurchaseDialog").objectReferenceValue as StaminaPurchaseConfirmationView;
            if (button == null || button.image == null || !button.image.raycastTarget || dialog == null)
                throw new InvalidOperationException("Home stamina purchase requires an authored raycastable button and dialog.");
        }

        [MenuItem("InkStone/Home/Validate Authored UI")]
        public static void Validate()
        {
            if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath))
            {
                var preview = EditorSceneManager.OpenPreviewScene(ScenePath);
                try { ValidateStaminaPurchaseBindings(preview); }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
                return;
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = UnityEngine.Object.FindFirstObjectByType<HomeSceneRoot>()
                ?? throw new InvalidOperationException("HomeSceneRoot is missing.");
            var canvas = GameObject.Find("HomeCanvas")?.GetComponent<Canvas>()
                ?? throw new InvalidOperationException("HomeCanvas is missing.");
            var layout = ReadV04Layout(canvas.transform);
            var safeArea = RequireV04(canvas.transform, "SafeArea");
            var statusRow = RequireV04(safeArea, "TopStatusRow").GetComponent<HorizontalLayoutGroup>();
            var actionColumn = RequireV04(safeArea, "TopActionColumn").GetComponent<VerticalLayoutGroup>();
            var bottomRow = RequireV04(safeArea, "BottomNavigationRow").GetComponent<HorizontalLayoutGroup>();

            if (statusRow == null || actionColumn == null || bottomRow == null ||
                statusRow.transform.childCount != 2 ||
                actionColumn.transform.childCount != 2 ||
                bottomRow.transform.childCount != 3)
            {
                throw new InvalidOperationException("Home UI v0.4 authored layout is incomplete.");
            }

            if (canvas.GetComponentsInChildren<Transform>(true)
                .Any(item => item.name == "MailButton"))
            {
                throw new InvalidOperationException("Home UI must not contain a MailButton.");
            }

            AssertV04Sprite(layout.Background, V04BackgroundPath);
            AssertV04Sprite(layout.MoneyValue.transform.parent.GetComponent<Image>(), V04MoneyPath);
            AssertV04Sprite(layout.StaminaValue.transform.parent.GetComponent<Image>(), V04StaminaPath);
            AssertV04Sprite(layout.SettingsButton.image, V04SettingsPath);
            AssertV04Sprite(layout.OrderButton.image, V04OrdersPath);
            AssertV04Sprite(layout.WarehouseButton.image, V04WarehouseCardPath);
            AssertV04Sprite(layout.MapButton.image, V04MapCardPath);
            AssertV04Sprite(layout.WorkshopButton.image, V04WorkshopCardPath);

            if (root.gameObject.scene != scene)
            {
                throw new InvalidOperationException("HomeSceneRoot must belong to the Home scene.");
            }

            Debug.Log("Home UI v0.4 validation passed.");
        }

        private static void RemoveLegacyCanvas(Transform root)
        {
            var canvases = new[]
            {
                GameObject.Find("PortraitCanvas"),
                GameObject.Find("HomeCanvas")
            };

            foreach (var canvas in canvases.Where(canvas => canvas != null).Distinct())
            {
                if (root.IsChildOf(canvas.transform))
                {
                    root.SetParent(null, true);
                }

                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        private static Canvas CreateV04Canvas()
        {
            var owner = new GameObject(
                "HomeCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = owner.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = owner.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            return canvas;
        }

        private static HomeV04Layout AuthorV04Layout(Transform canvas)
        {
            var background = CreateV04Image(
                canvas,
                "Background",
                GetSprite(V04BackgroundPath),
                false,
                false);
            StretchV04(background.rectTransform);

            var safeAreaOwner = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect));
            safeAreaOwner.transform.SetParent(canvas, false);
            StretchV04(safeAreaOwner.GetComponent<RectTransform>());
            var safeArea = safeAreaOwner.transform;

            var statusRow = CreateV04HorizontalLayout(
                safeArea,
                "TopStatusRow",
                new Vector2(.5f, 1f),
                new Vector2(0f, -48f),
                new Vector2(984f, 140f),
                24f,
                TextAnchor.UpperCenter);
            var moneyValue = CreateV04Status(
                statusRow,
                "MoneyStatus",
                "MoneyValue",
                GetSprite(V04MoneyPath),
                "银两",
                "0");
            var staminaValue = CreateV04Status(
                statusRow,
                "StaminaStatus",
                "StaminaValue",
                GetSprite(V04StaminaPath),
                "体力",
                "0 / 20");
            var staminaStatus = staminaValue.transform.parent.GetComponent<StaminaStatusView>()
                ?? staminaValue.transform.parent.gameObject.AddComponent<StaminaStatusView>();
            var staminaSerialized = new SerializedObject(staminaStatus);
            staminaSerialized.FindProperty("valueText").objectReferenceValue = staminaValue;
            staminaSerialized.ApplyModifiedPropertiesWithoutUndo();

            var actionColumn = CreateV04VerticalLayout(
                safeArea,
                "TopActionColumn",
                new Vector2(1f, 1f),
                new Vector2(-48f, -216f),
                new Vector2(320f, 208f),
                12f,
                TextAnchor.UpperRight);
            var settingsButton = CreateV04LabeledButton(
                actionColumn,
                "SettingsButton",
                GetSprite(V04SettingsPath),
                "设置",
                new Vector2(320f, 98f));
            var orderButton = CreateV04LabeledButton(
                actionColumn,
                "OrderButton",
                GetSprite(V04OrdersPath),
                "订单",
                new Vector2(320f, 98f));

            var navigation = CreateV04HorizontalLayout(
                safeArea,
                "BottomNavigationRow",
                new Vector2(.5f, 0f),
                new Vector2(0f, 48f),
                new Vector2(936f, 384f),
                24f,
                TextAnchor.LowerCenter);
            var warehouseButton = CreateV04CardButton(
                navigation,
                "WarehouseButton",
                GetSprite(V04WarehouseCardPath),
                "仓库");
            var mapButton = CreateV04CardButton(
                navigation,
                "MapButton",
                GetSprite(V04MapCardPath),
                "地图");
            var workshopButton = CreateV04CardButton(
                navigation,
                "WorkshopButton",
                GetSprite(V04WorkshopCardPath),
                "工坊");

            return new HomeV04Layout(
                background,
                settingsButton,
                warehouseButton,
                orderButton,
                mapButton,
                workshopButton,
                moneyValue,
                staminaValue,
                staminaStatus);
        }

        private static HomeV04Layout ReadV04Layout(Transform canvas)
        {
            var safeArea = RequireV04(canvas, "SafeArea");
            return new HomeV04Layout(
                RequireV04(canvas, "Background").GetComponent<Image>(),
                RequireV04(safeArea, "TopActionColumn/SettingsButton").GetComponent<Button>(),
                RequireV04(safeArea, "BottomNavigationRow/WarehouseButton").GetComponent<Button>(),
                RequireV04(safeArea, "TopActionColumn/OrderButton").GetComponent<Button>(),
                RequireV04(safeArea, "BottomNavigationRow/MapButton").GetComponent<Button>(),
                RequireV04(safeArea, "BottomNavigationRow/WorkshopButton").GetComponent<Button>(),
                RequireV04(safeArea, "TopStatusRow/MoneyStatus/MoneyValue").GetComponent<Text>(),
                RequireV04(safeArea, "TopStatusRow/StaminaStatus/StaminaValue").GetComponent<Text>(),
                RequireV04(safeArea, "TopStatusRow/StaminaStatus").GetComponent<StaminaStatusView>());
        }

        private static Transform CreateV04HorizontalLayout(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 position,
            Vector2 size,
            float spacing,
            TextAnchor alignment)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            owner.transform.SetParent(parent, false);
            PlaceV04(owner.GetComponent<RectTransform>(), anchor, position, size);
            var layout = owner.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return owner.transform;
        }

        private static Transform CreateV04VerticalLayout(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 position,
            Vector2 size,
            float spacing,
            TextAnchor alignment)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            owner.transform.SetParent(parent, false);
            PlaceV04(owner.GetComponent<RectTransform>(), anchor, position, size);
            var layout = owner.GetComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return owner.transform;
        }

        private static Text CreateV04Status(
            Transform parent,
            string name,
            string valueName,
            Sprite sprite,
            string label,
            string value)
        {
            var image = CreateV04Image(parent, name, sprite, false, true);
            AddV04LayoutElement(image.gameObject, new Vector2(480f, 140f));
            image.rectTransform.sizeDelta = new Vector2(480f, 140f);

            var labelText = CreateV04Text(image.transform, "Label", label, 28, TextAnchor.MiddleLeft);
            AnchorV04(labelText.rectTransform, new Vector2(.35f, .54f), new Vector2(.92f, .9f));
            var valueText = CreateV04Text(image.transform, valueName, value, 36, TextAnchor.MiddleLeft);
            AnchorV04(valueText.rectTransform, new Vector2(.35f, .1f), new Vector2(.92f, .62f));
            return valueText;
        }

        private static Button CreateV04LabeledButton(
            Transform parent,
            string name,
            Sprite sprite,
            string label,
            Vector2 size)
        {
            var image = CreateV04Image(parent, name, sprite, true, true);
            AddV04LayoutElement(image.gameObject, size);
            image.rectTransform.sizeDelta = size;
            var text = CreateV04Text(image.transform, "Label", label, 30, TextAnchor.MiddleCenter);
            AnchorV04(text.rectTransform, new Vector2(.31f, .14f), new Vector2(.93f, .88f));
            return ConfigureV04Button(image);
        }

        private static Button CreateV04CardButton(
            Transform parent,
            string name,
            Sprite sprite,
            string label)
        {
            var image = CreateV04Image(parent, name, sprite, true, true);
            var size = new Vector2(296f, 384f);
            AddV04LayoutElement(image.gameObject, size);
            image.rectTransform.sizeDelta = size;
            var text = CreateV04Text(image.transform, "Label", label, 34, TextAnchor.MiddleCenter);
            AnchorV04(text.rectTransform, new Vector2(.1f, .06f), new Vector2(.9f, .24f));
            return ConfigureV04Button(image);
        }

        private static Image CreateV04Image(
            Transform parent,
            string name,
            Sprite sprite,
            bool raycastTarget,
            bool preserveAspect)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            owner.transform.SetParent(parent, false);
            var image = owner.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = raycastTarget;
            image.preserveAspect = preserveAspect;
            return image;
        }

        private static Text CreateV04Text(
            Transform parent,
            string name,
            string value,
            int fontSize,
            TextAnchor alignment)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            owner.transform.SetParent(parent, false);
            var text = owner.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = new Color(.12f, .09f, .06f, 1f);
            text.raycastTarget = false;
            return text;
        }

        private static Button ConfigureV04Button(Image image)
        {
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(.96f, .96f, .96f, 1f),
                pressedColor = new Color(.82f, .82f, .82f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(1f, 1f, 1f, .5f),
                colorMultiplier = 1f,
                fadeDuration = .08f
            };
            return button;
        }

        private static void AddV04LayoutElement(GameObject owner, Vector2 size)
        {
            var element = owner.AddComponent<LayoutElement>();
            element.minWidth = size.x;
            element.preferredWidth = size.x;
            element.minHeight = size.y;
            element.preferredHeight = size.y;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
        }

        private static void PlaceV04(
            RectTransform rect,
            Vector2 anchor,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AnchorV04(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void StretchV04(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Transform RequireV04(Transform parent, string path) =>
            parent.Find(path)
            ?? throw new InvalidOperationException($"Home UI v0.4 is missing '{path}'.");

        private static void AssertV04Sprite(Image image, string path)
        {
            if (image == null || AssetDatabase.GetAssetPath(image.sprite) != path)
            {
                throw new InvalidOperationException($"Home UI must use '{path}'.");
            }
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject(
                    "EventSystem",
                    typeof(EventSystem),
                    typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
        }

        private static void ConfigureV04Art()
        {
            ConfigureV04Sprite(V04BackgroundPath, 4096, Vector4.zero);
            ConfigureV04Sprite(V04MoneyPath, 2048, new Vector4(48f, 48f, 48f, 48f));
            ConfigureV04Sprite(V04StaminaPath, 2048, new Vector4(48f, 48f, 48f, 48f));
            ConfigureV04Sprite(V04SettingsPath, 1024, new Vector4(36f, 36f, 36f, 36f));
            ConfigureV04Sprite(V04OrdersPath, 1024, new Vector4(36f, 36f, 36f, 36f));
            ConfigureV04Sprite(V04WarehouseCardPath, 2048, new Vector4(52f, 52f, 52f, 52f));
            ConfigureV04Sprite(V04MapCardPath, 2048, new Vector4(52f, 52f, 52f, 52f));
            ConfigureV04Sprite(V04WorkshopCardPath, 2048, new Vector4(52f, 52f, 52f, 52f));
        }

        private static void ConfigureV04Sprite(string path, int maxTextureSize, Vector4 border)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                throw new InvalidOperationException($"No TextureImporter is available at '{path}'.");
            }

            var changed = importer.textureType != TextureImporterType.Sprite ||
                          importer.spriteImportMode != SpriteImportMode.Single ||
                          !importer.alphaIsTransparency ||
                          importer.mipmapEnabled ||
                          importer.wrapMode != TextureWrapMode.Clamp ||
                          importer.maxTextureSize != maxTextureSize ||
                          importer.spriteBorder != border;
            if (!changed)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maxTextureSize;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        private sealed class HomeV04Layout
        {
            public HomeV04Layout(
                Image background,
                Button settingsButton,
                Button warehouseButton,
                Button orderButton,
                Button mapButton,
                Button workshopButton,
                Text moneyValue,
                Text staminaValue,
                StaminaStatusView staminaStatus)
            {
                Background = background;
                SettingsButton = settingsButton;
                WarehouseButton = warehouseButton;
                OrderButton = orderButton;
                MapButton = mapButton;
                WorkshopButton = workshopButton;
                MoneyValue = moneyValue;
                StaminaValue = staminaValue;
                StaminaStatus = staminaStatus;
            }

            public Image Background { get; }
            public Button SettingsButton { get; }
            public Button WarehouseButton { get; }
            public Button OrderButton { get; }
            public Button MapButton { get; }
            public Button WorkshopButton { get; }
            public Text MoneyValue { get; }
            public Text StaminaValue { get; }
            public StaminaStatusView StaminaStatus { get; }
        }

        private static GameObject CreateCanvas()
        {
            var owner = new GameObject(
                "PortraitCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = owner.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = owner.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(887f, 1774f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            return owner;
        }

        private static Transform EnsureSafeArea(Transform canvas)
        {
            var existing = canvas.Find("SafeArea");
            if (existing != null) return existing;
            var owner = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect));
            owner.transform.SetParent(canvas, false);
            var rect = owner.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return owner.transform;
        }

        private static Transform EnsureStatusRow(Transform safeArea)
        {
            var existing = safeArea.Find("TopLeftStatusRow");
            if (existing != null) return existing;
            var owner = new GameObject("TopLeftStatusRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            owner.transform.SetParent(safeArea, false);
            PlaceCorner(owner.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(576f, 88f));
            var layout = owner.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return owner.transform;
        }

        private static Transform EnsureActionColumn(Transform safeArea)
        {
            var existing = safeArea.Find("TopRightActionColumn");
            if (existing != null) return existing;
            var owner = new GameObject("TopRightActionColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
            owner.transform.SetParent(safeArea, false);
            PlaceCorner(owner.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(154f, 216f));
            var layout = owner.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return owner.transform;
        }

        private static void PlaceCorner(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void MoveToLayout(Transform item, Transform parent, Vector2 size)
        {
            if (item.parent != parent)
            {
                item.SetParent(parent, false);
                var rect = item.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size;
            }
        }

        private static Text FindText(Transform root, string ownerName, string textName)
        {
            var owner = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ownerName);
            return owner == null
                ? null
                : owner.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name == textName);
        }

        private static Button FindButton(Transform root, string name)
        {
            var owner = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            return owner == null ? null : owner.GetComponent<Button>();
        }

        private static Text CreateStatus(
            Transform parent,
            string name,
            string valueName,
            Sprite sprite,
            Vector2 anchor,
            string value)
        {
            var panel = CreateImage(parent, name, sprite, anchor, new Vector2(310f, 96f), false);
            var valueText = CreateText(panel.transform, valueName, value, 25, TextAnchor.MiddleRight);
            var rect = valueText.rectTransform;
            rect.anchorMin = new Vector2(.63f, .1f);
            rect.anchorMax = new Vector2(.93f, .9f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return valueText;
        }

        private static Image CreateImage(
            Transform parent,
            string name,
            Sprite sprite,
            Vector2 anchor,
            Vector2 size,
            bool raycastTarget)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            owner.transform.SetParent(parent, false);

            var rect = owner.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;

            var image = owner.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = raycastTarget;
            image.color = Color.white;
            return image;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            Sprite sprite,
            Vector2 anchor,
            Vector2 size)
        {
            var image = CreateImage(parent, name, sprite, anchor, size, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(.92f, .92f, .92f, 1f),
                pressedColor = new Color(.78f, .78f, .78f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(1f, 1f, 1f, .5f),
                colorMultiplier = 1f,
                fadeDuration = .1f
            };
            return button;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string value,
            int fontSize,
            TextAnchor alignment)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            owner.transform.SetParent(parent, false);

            var text = owner.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = new Color(.12f, .12f, .12f, 1f);
            text.raycastTarget = false;
            return text;
        }

        private static Sprite GetSprite(string assetPath)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
            if (sprite == null)
            {
                throw new InvalidOperationException($"No Sprite is available at '{assetPath}'.");
            }

            return sprite;
        }

        private static void ConfigureSpriteImport(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
            {
                throw new InvalidOperationException($"No TextureImporter is available at '{assetPath}'.");
            }

            var changed = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.mipmapEnabled ||
                !importer.alphaIsTransparency ||
                importer.wrapMode != TextureWrapMode.Clamp;
            if (!changed)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static void BindHomeRoot(
            HomeSceneRoot root,
            Button settingsButton,
            Button warehouseButton,
            Button orderButton,
            Button mapButton,
            Button workshopButton,
            Text moneyValueText,
            Text staminaValueText,
            StaminaStatusView staminaStatus)
        {
            var serializedRoot = new SerializedObject(root);
            serializedRoot.FindProperty("settingsButton").objectReferenceValue = settingsButton;
            serializedRoot.FindProperty("warehouseButton").objectReferenceValue = warehouseButton;
            serializedRoot.FindProperty("orderButton").objectReferenceValue = orderButton;
            serializedRoot.FindProperty("mapButton").objectReferenceValue = mapButton;
            serializedRoot.FindProperty("workshopButton").objectReferenceValue = workshopButton;
            serializedRoot.FindProperty("moneyValueText").objectReferenceValue = moneyValueText;
            serializedRoot.FindProperty("staminaValueText").objectReferenceValue = staminaValueText;
            serializedRoot.FindProperty("staminaStatusView").objectReferenceValue = staminaStatus;
            serializedRoot.ApplyModifiedPropertiesWithoutUndo();
            RepairStaminaPurchaseBindings(root.gameObject.scene);
        }

        private static void EnsureBuildSettings()
        {
            if (EditorBuildSettings.scenes.All(scene =>
                    !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase)))
            {
                EditorBuildSettings.scenes = EditorBuildSettings.scenes
                    .Append(new EditorBuildSettingsScene(ScenePath, true))
                    .ToArray();
            }
        }
    }
}
#endif
