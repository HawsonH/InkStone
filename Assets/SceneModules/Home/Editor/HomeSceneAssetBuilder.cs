#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
        private const string BackgroundPath = ArtPath + "HomeMainBackground.png";
        private const string MoneyPath = ArtPath + "buttons/btn_money.png";
        private const string StaminaPath = ArtPath + "buttons/btn_stamina.png";
        private const string OrdersPath = ArtPath + "buttons/btn_orders.png";
        private const string SettingsPath = ArtPath + "buttons/btn_settings.png";
        private const string MapCardPath = ArtPath + "frames/card_map.png";
        private const string MarketCardPath = ArtPath + "frames/card_market.png";
        private const string WarehouseCardPath = ArtPath + "frames/card_warehouse.png";

        [MenuItem("InkStone/Build Home Scene")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("HomeSceneRoot").AddComponent<HomeSceneRoot>();
            var canvas = CreateCanvas();

            CreateImage(
                canvas.transform,
                "Background",
                GetSprite(BackgroundPath),
                new Vector2(.5f, .5f),
                new Vector2(887f, 1774f),
                false);

            var moneyValueText = CreateStatus(
                canvas.transform,
                "MoneyStatus",
                "MoneyValue",
                GetSprite(MoneyPath),
                new Vector2(.31f, .925f),
                "0");
            var staminaValueText = CreateStatus(
                canvas.transform,
                "StaminaStatus",
                "StaminaValue",
                GetSprite(StaminaPath),
                new Vector2(.69f, .925f),
                "0 / 20");

            var settingsButton = CreateButton(
                canvas.transform,
                "SettingsButton",
                GetSprite(SettingsPath),
                new Vector2(.87f, .89f),
                new Vector2(154f, 100f));
            var orderButton = CreateButton(
                canvas.transform,
                "OrderButton",
                GetSprite(OrdersPath),
                new Vector2(.87f, .81f),
                new Vector2(154f, 100f));
            var mapButton = CreateButton(
                canvas.transform,
                "MapButton",
                GetSprite(MapCardPath),
                new Vector2(.18f, .19f),
                new Vector2(230f, 234f));
            var marketButton = CreateButton(
                canvas.transform,
                "MarketButton",
                GetSprite(MarketCardPath),
                new Vector2(.5f, .19f),
                new Vector2(230f, 234f));
            var warehouseButton = CreateButton(
                canvas.transform,
                "WarehouseButton",
                GetSprite(WarehouseCardPath),
                new Vector2(.82f, .19f),
                new Vector2(230f, 234f));

            BindHomeRoot(
                root,
                settingsButton,
                warehouseButton,
                orderButton,
                mapButton,
                marketButton,
                moneyValueText,
                staminaValueText);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Home scene rebuilt from portrait Art assets.");
        }

        /// <summary>Entry point used by Unity batch mode in CI and local verification.</summary>
        public static void BuildFromCommandLine() => Build();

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

        private static void BindHomeRoot(
            HomeSceneRoot root,
            Button settingsButton,
            Button warehouseButton,
            Button orderButton,
            Button mapButton,
            Button marketButton,
            Text moneyValueText,
            Text staminaValueText)
        {
            var serializedRoot = new SerializedObject(root);
            serializedRoot.FindProperty("settingsButton").objectReferenceValue = settingsButton;
            serializedRoot.FindProperty("warehouseButton").objectReferenceValue = warehouseButton;
            serializedRoot.FindProperty("orderButton").objectReferenceValue = orderButton;
            serializedRoot.FindProperty("mapButton").objectReferenceValue = mapButton;
            serializedRoot.FindProperty("marketButton").objectReferenceValue = marketButton;
            serializedRoot.FindProperty("moneyValueText").objectReferenceValue = moneyValueText;
            serializedRoot.FindProperty("staminaValueText").objectReferenceValue = staminaValueText;
            serializedRoot.ApplyModifiedPropertiesWithoutUndo();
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
