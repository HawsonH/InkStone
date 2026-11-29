#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using InkStone.Shared;
using InkStone.Shared.UI;
using InkStone.SceneModules.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Editor
{
    /// <summary>Explicit one-time migration; daily module builders only validate migrated scenes.</summary>
    public static class UnifiedUiMigration
    {
        public const string ThemePath = "Assets/Shared/UI/Resources/UI/UiTheme.asset";
        private const string Prefabs = "Assets/Shared/UI/Prefabs/";
        private const string PaperPath = "Assets/SceneModules/Settlement/Art/UIv04/Generated/settlement_panel_generated.png";
        public static readonly string[] ScenePaths = {
            "Assets/SceneModules/Home/Scenes/Home.unity", "Assets/SceneModules/Settings/Scenes/Settings.unity",
            "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity", "Assets/SceneModules/Order/Scenes/Order.unity",
            "Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity", "Assets/SceneModules/Design/Scenes/Design.unity",
            "Assets/SceneModules/Map/Scenes/Map.unity", "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
            "Assets/SceneModules/Carving/Scenes/Carving.unity", "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity",
            "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity", "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
            "Assets/SceneModules/Shop/Scenes/Shop.unity"
        };

        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                CreateTheme();
                CreatePrefabs();
                MigrateItemPrefabs();
                foreach (var path in ScenePaths)
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    if (scene.GetRootGameObjects().Any(r => r.GetComponentInChildren<ResponsivePageLayout>(true) != null))
                    {
                        UiMigrationGuard.ValidateIfMigrated(path);
                        continue;
                    }
                    if (scene.name == "Shop") AuthorShop(scene);
                    var canvas = All<Canvas>(scene).First(c => c.isRootCanvas);
                    var content = PrepareCanvas(canvas);
                    StyleScene(scene);
                    switch (scene.name)
                    {
                        case "Home": Home(scene, content); break;
                        case "Settings": Settings(scene, content); break;
                        case "Warehouse": Warehouse(scene, content); break;
                        case "Order": Orders(scene, content); break;
                        case "MaterialSelection": Selection(scene, content); break;
                        case "Design": Design(scene, content); break;
                        case "Map": Map(scene, content); break;
                        case "Quarry": Quarry(scene, content); break;
                        case "Carving": Carving(scene, content); break;
                        case "Polishing": Scratch(scene, content, false); break;
                        case "Waxing": Scratch(scene, content, true); break;
                        case "Settlement": Settlement(scene, content); break;
                        case "Shop": Shop(scene, content); break;
                    }
                    if (scene.name == "Home" || scene.name == "Quarry")
                    {
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Shared/UI/Resources/UI/StaminaPurchaseConfirmation.prefab");
                        PrefabUtility.InstantiatePrefab(prefab, content);
                    }
                    Canvas.ForceUpdateCanvases();
                    foreach (var layout in All<ResponsivePageLayout>(scene)) layout.Refresh();
                    InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log("Unified UI migrated: " + path);
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (setup.Any(s => s.isLoaded && !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
            }
        }

        [MenuItem("InkStone/UI/Validate Unified Portrait Layout")]
        public static void Validate()
        {
            foreach (var path in ScenePaths)
                if (!UiMigrationGuard.ValidateIfMigrated(path)) throw new InvalidOperationException("Page not migrated: " + path);
        }

        public static void Refine()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            MigrateItemPrefabs();
            RefineSharedSlider();
            foreach (var path in ScenePaths)
            {
                var scene = EditorSceneManager.OpenScene(path);
                var layout = All<ResponsivePageLayout>(scene).Single();
                foreach (var canvas in All<Canvas>(scene))
                {
                    var scaler = canvas.GetComponent<CanvasScaler>();
                    if (scaler == null) continue;
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1080, 1920);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                }
                foreach (var camera in All<Camera>(scene))
                {
                    var fixedDisplay = camera.GetComponent("PortraitFixedDisplay");
                    if (fixedDisplay != null) Object.DestroyImmediate(fixedDisplay);
                    camera.rect = new Rect(0, 0, 1, 1);
                }
                // Keep the illustration-only orbit independent of button surface/press styling.
                foreach (var view in All<InkStone.SceneModules.MaterialSelection.EllipticalStoneCarouselItemView>(scene))
                {
                    var style = view.GetComponent<UiSurfaceStyle>();
                    if (style != null) Object.DestroyImmediate(style);
                    var press = view.GetComponent<UiPressFeedback>();
                    if (press != null) Object.DestroyImmediate(press);
                    var image = view.GetComponent<Image>();
                    if (image != null) { image.sprite = null; image.color = new Color(1, 1, 1, .003f); }
                }
                foreach (var card in All<InkStone.SceneModules.Order.OrderCardView>(scene)) StyleOrderCard(card.gameObject);
                if (scene.name == "Order")
                    foreach (var group in All<VerticalLayoutGroup>(scene))
                        if (group.GetComponentInChildren<InkStone.SceneModules.Order.OrderCardView>(true) != null)
                        { group.childControlHeight = true; group.childForceExpandHeight = false; }
                foreach (var marker in All<InkStone.SceneModules.Map.MapLocationMarkerView>(scene))
                {
                    foreach (var style in marker.GetComponentsInChildren<UiSurfaceStyle>(true)) Object.DestroyImmediate(style);
                    foreach (var press in marker.GetComponentsInChildren<UiPressFeedback>(true)) Object.DestroyImmediate(press);
                    var catalog = AssetDatabase.LoadAssetAtPath<InkStone.GameContent.Art.LocationCatalog>("Assets/GameContent/Art/Locations/LocationCatalog.asset");
                    var entry = catalog.Locations.FirstOrDefault(e => e.LocationId == marker.LocationId);
                    if (entry != null) marker.SetEditorPreview(entry.MapPin);
                }
                foreach (var button in All<Button>(scene))
                {
                    if (button.GetComponentInParent<InkStone.SceneModules.MaterialSelection.EllipticalStoneCarouselItemView>() != null ||
                        button.GetComponentInParent<InkStone.SceneModules.Map.MapLocationMarkerView>() != null) continue;
                    if (button.GetComponent<ShopProductView>() != null) continue;
                    if (scene.name == "Warehouse" && button.transform.Find("Frame") is Transform oldFrame)
                    {
                        Object.DestroyImmediate(oldFrame.gameObject);
                        button.targetGraphic = button.GetComponent<Image>();
                    }
                    foreach (var label in button.GetComponentsInChildren<Text>(true))
                    {
                        if (scene.name == "Home" && new[] { "WarehouseButton", "MapButton", "WorkshopButton" }.Contains(button.name))
                        {
                            Place(label.rectTransform, new Vector2(.5f, 0), new Vector2(0, 66), new Vector2(264, 96));
                            continue;
                        }
                        Stretch(label.rectTransform, new Vector2(18, 12), new Vector2(-18, -12));
                    }
                }
                foreach (var label in All<Text>(scene))
                    foreach (var effect in label.GetComponents<Shadow>()) Object.DestroyImmediate(effect);
                foreach (var slot in All<InkStone.SceneModules.Warehouse.WarehouseItemSlotView>(scene)) StyleWarehouseSlot(slot);
                if (scene.name == "Warehouse")
                {
                    var tabs = Find<Transform>(scene, "CategoryTabs");
                    foreach (var label in tabs.GetComponentsInChildren<Text>(true))
                        Ensure<UiTextStyle>(label.gameObject).Configure(UiTextRole.Caption);
                    var scrollbar = Find<Scrollbar>(scene, "InventoryScrollbar");
                    if (scrollbar != null)
                    {
                        Surface(scrollbar.GetComponent<Image>(), UiSurfaceRole.Track);
                        Surface(scrollbar.handleRect.GetComponent<Image>(), UiSurfaceRole.Fill);
                    }
                    RefineWarehouseDetail(scene);
                }
                if (scene.name == "Settings") RefineSettings(scene);
                if (scene.name == "Home") RefineHomeStatus(scene);
                if (scene.name == "Quarry") RefineQuarry(scene, layout.Content);
                if (scene.name == "Polishing" || scene.name == "Waxing")
                {
                    var paper = Find<Image>(scene, "ProcessInstructionPanel") ?? AddImage(layout.Content, "ProcessInstructionPanel");
                    Surface(paper, UiSurfaceRole.Paper); paper.raycastTarget = false;
                    Place(paper.rectTransform, new Vector2(.5f, 0), new Vector2(0, 192), new Vector2(984, 192));
                    var label = Find<Text>(scene, "InstructionLabel"); label.transform.SetParent(paper.transform, false);
                    Stretch(label.rectTransform, new Vector2(24, 12), new Vector2(-24, -12));
                    var indicators = All<Image>(scene).Where(i => i.name.StartsWith("LayerIndicator_")).OrderBy(i => i.name).ToArray();
                    for (var i = 0; i < indicators.Length; i++)
                    {
                        indicators[i].transform.SetParent(layout.Content, false);
                        Place(indicators[i].rectTransform, new Vector2(.5f, 1), new Vector2((i - 1) * 48, -300), new Vector2(24, 24));
                    }
                }
                if (scene.name == "Settlement")
                {
                    var preview = Find<RectTransform>(scene, "FinishedPreviewCard");
                    var visual = Find<Image>(scene, "FinishedInkstoneVisual");
                    visual.transform.SetParent(preview, false);
                    Ensure<VisibleSpriteImage>(visual.gameObject);
                    foreach (var name in new[] { "InkstoneNameText", "QualityText" })
                    {
                        var text = Find<Text>(scene, name); text.gameObject.SetActive(true);
                        Ensure<UiTextStyle>(text.gameObject).Configure(name == "InkstoneNameText" ? UiTextRole.Emphasis : UiTextRole.Body);
                    }
                }
                foreach (var button in All<Button>(scene).Where(b => b.name == "SettingsButton" || b.name == "SettingsOverlayButton"))
                {
                    button.GetComponent<RectTransform>().sizeDelta = new Vector2(240, 144);
                    // The overlay button is icon-only; only the legacy text button needs a label.
                    if (button.name == "SettingsButton" && button.GetComponentInChildren<Text>(true) == null)
                    {
                        var label = AddText(button.transform, "Label", "设置", UiTextRole.Caption);
                        Stretch(label.rectTransform, new Vector2(12, 12), new Vector2(-12, -12));
                    }
                }
                if (scene.name == "Shop")
                {
                    foreach (var product in All<ShopProductView>(scene)) RefineShopProduct(product);
                    foreach (var entry in new[] { ("PageTitle", "集市"), ("InkstoneTab", "砚台"), ("Return", "返回"), ("Sell", "出售"), ("Confirm", "确认出售"), ("Close", "关闭") })
                    {
                        var owner = Find<Transform>(scene, entry.Item1);
                        if (owner != null) LocalizedText.Set(owner.GetComponentInChildren<Text>(true), entry.Item2);
                    }
                }
                foreach (var text in All<Text>(scene))
                    if (text.font != UiTheme.SharedFont) Ensure<UiTextStyle>(text.gameObject).Configure(UiTextRole.Body);
                layout.Refresh();
                InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
                RecordPrefabOverrides(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            var slotPath = "Assets/SceneModules/Warehouse/Prefabs/WarehouseItemSlot.prefab";
            var slotPrefab = PrefabUtility.LoadPrefabContents(slotPath);
            try { StyleWarehouseSlot(slotPrefab.GetComponent<InkStone.SceneModules.Warehouse.WarehouseItemSlotView>()); PrefabUtility.SaveAsPrefabAsset(slotPrefab, slotPath); }
            finally { PrefabUtility.UnloadPrefabContents(slotPrefab); }
            var productPath = "Assets/SceneModules/Shop/Prefabs/ShopProduct.prefab";
            var productPrefab = PrefabUtility.LoadPrefabContents(productPath);
            try { RefineShopProduct(productPrefab.GetComponent<ShopProductView>()); PrefabUtility.SaveAsPrefabAsset(productPrefab, productPath); }
            finally { PrefabUtility.UnloadPrefabContents(productPrefab); }
            var settingsPath = "Assets/GameSystems/GameFlow/Unity/Resources/SettingsOverlayButton.prefab";
            var settings = PrefabUtility.LoadPrefabContents(settingsPath);
            try
            {
                var rect = (RectTransform)settings.transform; rect.sizeDelta = new Vector2(240, 144);
                foreach (var label in settings.GetComponentsInChildren<Text>(true)) Ensure<UiTextStyle>(label.gameObject).Configure(UiTextRole.Caption);
                PrefabUtility.SaveAsPrefabAsset(settings, settingsPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(settings); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
        }

        private static void RecordPrefabOverrides(Scene scene)
        {
            foreach (var transform in All<Transform>(scene))
                foreach (var component in transform.GetComponents<Component>())
                    if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        private static void RefineSharedSlider()
        {
            var path = Prefabs + "Slider.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var slider = prefab.GetComponent<Slider>();
                var style = prefab.GetComponent<UiSurfaceStyle>(); if (style != null) Object.DestroyImmediate(style);
                prefab.GetComponent<Image>().color = new Color(1, 1, 1, .001f);
                var track = prefab.transform.Find("Track")?.GetComponent<Image>() ?? AddImage(prefab.transform, "Track");
                Surface(track, UiSurfaceRole.Track); Place(track.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(600, 36));
                track.transform.SetAsFirstSibling(); track.raycastTarget = false;
                var area = prefab.transform.Find("FillArea") as RectTransform ?? NewRect(prefab.transform, "FillArea");
                Place(area, new Vector2(.5f, .5f), Vector2.zero, new Vector2(576, 20));
                slider.fillRect.SetParent(area, false); slider.fillRect.sizeDelta = Vector2.zero;
                slider.fillRect.anchoredPosition = Vector2.zero;
                var handleArea = prefab.transform.Find("HandleArea") as RectTransform ?? NewRect(prefab.transform, "HandleArea");
                Place(handleArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(576, 96));
                slider.handleRect.SetParent(handleArea, false); slider.handleRect.sizeDelta = new Vector2(48, 0);
                slider.handleRect.anchoredPosition = Vector2.zero;
                InkStone.Shared.Editor.AuthoredUiControlArt.ApplySharedPrefab(prefab);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static void RefineWarehouseDetail(Scene scene)
        {
            var detail = All<InkStone.SceneModules.Warehouse.WarehouseFinishedDetailView>(scene).Single();
            var data = new SerializedObject(detail);
            var panel = Find<RectTransform>(scene, "DetailPanel");
            foreach (var entry in new[] { ("nameText", 200f, 96f), ("materialText", 720f, 96f), ("designText", 840f, 96f), ("scoreText", 1008f, 144f), ("resultText", 1176f, 144f) })
            {
                var text = (Text)data.FindProperty(entry.Item1).objectReferenceValue;
                text.transform.SetParent(panel, false);
                Place(text.rectTransform, new Vector2(.5f, 1), new Vector2(0, -entry.Item2), new Vector2(792, entry.Item3));
                Ensure<UiTextStyle>(text.gameObject).Configure(entry.Item1 == "nameText" ? UiTextRole.Emphasis : UiTextRole.Caption);
            }
            var visual = (Image)data.FindProperty("itemImage").objectReferenceValue;
            visual.transform.SetParent(panel, false); Place(visual.rectTransform, new Vector2(.5f, 1), new Vector2(0, -444), new Vector2(648, 432));
            var sale = (Button)data.FindProperty("saleButton").objectReferenceValue;
            sale.transform.SetParent(panel, false); Place((RectTransform)sale.transform, new Vector2(.5f, 0), new Vector2(0, 120), new Vector2(600, 144));
        }

        private static void RefineShopProduct(ShopProductView view)
        {
            var name = view.transform.Find("Name").GetComponent<Text>();
            var value = view.transform.Find("Value").GetComponent<Text>();
            Place(name.rectTransform, new Vector2(.5f, .27f), Vector2.zero, new Vector2(408, 96));
            Place(value.rectTransform, new Vector2(.5f, .10f), Vector2.zero, new Vector2(408, 96));
            Ensure<UiTextStyle>(name.gameObject).Configure(UiTextRole.Caption);
            Ensure<UiTextStyle>(value.gameObject).Configure(UiTextRole.Caption);
        }

        private static void RefineQuarry(Scene s, RectTransform c)
        {
            var progress = All<InkStone.SceneModules.Quarry.MiningProgressBar>(s).Single();
            var quarryRoot = All<InkStone.SceneModules.Quarry.QuarrySceneRoot>(s).Single();
            var charge = All<InkStone.SceneModules.Quarry.MiningChargeBar>(s).SingleOrDefault()
                ?? quarryRoot.gameObject.AddComponent<InkStone.SceneModules.Quarry.MiningChargeBar>();
            Set(quarryRoot, "chargeBar", charge);
            foreach (var entry in new[] { ("QuarryCharge", (Object)charge, 312f, "力度 {0}%"), ("QuarryProgress", (Object)progress, 456f, "进度 {0}%") })
            {
                var track = Find<Image>(s, entry.Item1) ?? AddImage(c, entry.Item1);
                Surface(track, UiSurfaceRole.Track); Place(track.rectTransform, new Vector2(.5f, 1), new Vector2(0, -entry.Item3), new Vector2(888, 40));
                var existing = track.transform.Find("Fill");
                var fill = existing != null ? existing.GetComponent<Image>() : AddImage(track.transform, "Fill");
                Surface(fill, UiSurfaceRole.Fill); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
                Stretch(fill.rectTransform, new Vector2(8, 8), new Vector2(-8, -8)); fill.raycastTarget = false;
                var caption = Find<Text>(s, entry.Item1 + "Label") ?? AddText(c, entry.Item1 + "Label", "", UiTextRole.Caption);
                Place(caption.rectTransform, new Vector2(.5f, 1), new Vector2(0, -entry.Item3 + 60), new Vector2(888, 72));
                LocalizedText.Set(caption, entry.Item4, 0);
                Set(entry.Item2, "uiFill", fill); Set(entry.Item2, "uiLabel", caption);
            }
            var oldCharge = charge.transform.Find("ChargeBarVisual"); if (oldCharge != null) Object.DestroyImmediate(oldCharge.gameObject);
            foreach (var renderer in progress.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(renderer);
            var status = Find<StaminaStatusView>(s, "StaminaStatus");
            var data = new SerializedObject(status);
            var oldFill = data.FindProperty("fillImage").objectReferenceValue as Image;
            if (oldFill != null) Object.DestroyImmediate(oldFill.gameObject);
            Set(status, "fillImage", null);
            var image = Ensure<Image>(status.gameObject); Surface(image, UiSurfaceRole.Paper);
            foreach (var child in status.GetComponentsInChildren<Image>(true))
                if (child != image && child.name != "StatusIcon") Object.DestroyImmediate(child);
            var existingIcon = status.transform.Find("StatusIcon");
            var icon = existingIcon != null ? existingIcon.GetComponent<Image>() : AddImage(status.transform, "StatusIcon");
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Shared/UI/Icons/Home_stamina.asset"); icon.preserveAspect = true; icon.raycastTarget = false;
            Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(72, 0), new Vector2(96, 96));
            var value = (Text)new SerializedObject(status).FindProperty("valueText").objectReferenceValue;
            Place(value.rectTransform, new Vector2(.5f, .5f), new Vector2(48, 0), new Vector2(288, 96));
            Ensure<UiTextStyle>(value.gameObject).Configure(UiTextRole.Emphasis);
            var button = status.GetComponent<Button>(); if (button != null) button.targetGraphic = image;
        }

        private static void RefineHomeStatus(Scene scene)
        {
            Directory.CreateDirectory("Assets/Shared/UI/Icons");
            foreach (var entry in new[] { ("MoneyStatus", "MoneyValue", "money"), ("StaminaStatus", "StaminaValue", "stamina") })
            {
                var status = Find<Image>(scene, entry.Item1);
                if (status == null) continue;
                var iconPath = "Assets/Shared/UI/Icons/Home_" + entry.Item3 + ".asset";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                if (sprite == null)
                {
                    var source = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SceneModules/Home/Art/UIv04/status_" + entry.Item3 + ".png");
                    var rect = source.rect;
                    // Extract only the existing emblem, leaving the original PNG and importer untouched.
                    sprite = Sprite.Create(source.texture, new Rect(rect.x + rect.width * .12f, rect.y + rect.height * .22f,
                        rect.width * .17f, rect.height * .55f), new Vector2(.5f, .5f), 100);
                    sprite.name = "Home_" + entry.Item3;
                    AssetDatabase.CreateAsset(sprite, iconPath);
                }
                Surface(status, UiSurfaceRole.Paper);
                var existing = status.transform.Find("StatusIcon");
                var icon = existing != null ? existing.GetComponent<Image>() : AddImage(status.transform, "StatusIcon");
                icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
                Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(84, 0), new Vector2(96, 96));
                var value = Find<Text>(scene, entry.Item2);
                Place(value.rectTransform, new Vector2(.5f, .5f), new Vector2(60, 0), new Vector2(300, 96));
                Ensure<UiTextStyle>(value.gameObject).Configure(UiTextRole.Emphasis);
            }
        }

        private static void StyleWarehouseSlot(InkStone.SceneModules.Warehouse.WarehouseItemSlotView slot)
        {
            var data = new SerializedObject(slot);
            var frame = (Image)data.FindProperty("frameImage").objectReferenceValue;
            var selection = (Image)data.FindProperty("selectionImage").objectReferenceValue;
            var item = (Image)data.FindProperty("itemImage").objectReferenceValue;
            Surface(frame, UiSurfaceRole.Paper); Surface(selection, UiSurfaceRole.Selection);
            selection.fillCenter = false;
            Ensure<VisibleSpriteImage>(item.gameObject);
        }

        private static void RefineSettings(Scene s)
        {
            var panel = Find<RectTransform>(s, "SettingsPanel");
            foreach (var tuple in new[] { ("Music", 120f), ("SoundEffects", -120f) })
            {
                var group = Find<RectTransform>(s, "AudioGroup");
                var row = Position(s, group, tuple.Item1 + "Row", new Vector2(.5f, .5f), new Vector2(0, tuple.Item2), new Vector2(888, 216));
                Position(s, row, tuple.Item1 + "Icon", new Vector2(0, .5f), new Vector2(72, 0), new Vector2(96, 96));
                Position(s, row, tuple.Item1 + "Label", new Vector2(0, 1), new Vector2(360, -36), new Vector2(432, 72));
                var frame = Position(s, row, tuple.Item1 + "SliderFrame", new Vector2(.5f, 0), new Vector2(24, 72), new Vector2(576, 144));
                if (frame != null) frame.GetComponent<Image>().enabled = false;
                var sliderRect = Position(s, frame, tuple.Item1 + "VolumeSlider", new Vector2(.5f, .5f), Vector2.zero, new Vector2(480, 144));
                var hit = Ensure<Image>(sliderRect.gameObject); hit.color = new Color(1, 1, 1, .001f);
                var background = sliderRect.Find("Background").GetComponent<Image>();
                Surface(background, UiSurfaceRole.Track); Place(background.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(480, 36));
                var fillArea = (RectTransform)sliderRect.Find("FillArea");
                Place(fillArea, new Vector2(.5f, .5f), Vector2.zero, new Vector2(456, 20));
                var slider = sliderRect.GetComponent<Slider>();
                Surface(slider.fillRect.GetComponent<Image>(), UiSurfaceRole.Fill);
                Place((RectTransform)slider.handleRect.parent, new Vector2(.5f, .5f), Vector2.zero, new Vector2(456, 96));
                // Slider drives both vertical anchors to stretch; the container owns the visible height.
                slider.handleRect.sizeDelta = new Vector2(48, 0);
                Position(s, row, tuple.Item1 + "VolumeValue", new Vector2(1, .5f), new Vector2(-72, -24), new Vector2(144, 96));
            }
            foreach (var toggle in All<Toggle>(s))
            {
                var rect = (RectTransform)toggle.transform;
                rect.sizeDelta = new Vector2(Mathf.Max(240, rect.sizeDelta.x), 144);
                foreach (var label in toggle.GetComponentsInChildren<Text>(true)) Stretch(label.rectTransform, new Vector2(24, 12), new Vector2(-24, -12));
            }
            Position(s, panel, "LanguageGroup", new Vector2(.5f, .5f), new Vector2(0, -192), new Vector2(888, 288));
            Position(s, Find<RectTransform>(s, "LanguageGroup"), "LanguageTitle", new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(480, 72));
            var haptics = Find<Toggle>(s, "HapticsToggle");
            haptics.GetComponent<RectTransform>().sizeDelta = new Vector2(144, 144);
            var check = haptics.graphic as Image;
            var style = check.GetComponent<UiSurfaceStyle>(); if (style != null) Object.DestroyImmediate(style);
            check.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            check.color = UiTheme.Current.Selection; check.type = Image.Type.Simple;
            Place(check.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(96, 96));
        }

        private static void CreateTheme()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
            AssetDatabase.Refresh();
            var importer = (TextureImporter)AssetImporter.GetAtPath(PaperPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteBorder = new Vector4(96, 96, 96, 96);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null) { theme = ScriptableObject.CreateInstance<UiTheme>(); AssetDatabase.CreateAsset(theme, ThemePath); }
            Set(theme, "bodyFont", AssetDatabase.LoadAssetAtPath<Font>("Assets/Shared/UI/Fonts/SourceHanSansSC-Regular.otf"));
            Set(theme, "paper", AssetDatabase.LoadAssetAtPath<Sprite>(PaperPath));
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        private static void CreatePrefabs()
        {
            Directory.CreateDirectory(Prefabs);
            foreach (var name in new[] { "BackButton", "PrimaryButton", "SecondaryButton" })
            {
                var button = AddButton(null, name, "", name == "PrimaryButton");
                button.GetComponent<RectTransform>().sizeDelta = new Vector2(384, 144);
                Save(button.gameObject, Prefabs + name + ".prefab");
            }
            foreach (var name in new[] { "InstructionPanel", "FeedbackPanel", "ModalPanel" })
            {
                var panel = AddImage(null, name);
                Surface(panel, UiSurfaceRole.Paper);
                panel.rectTransform.sizeDelta = new Vector2(888, name == "ModalPanel" ? 720 : 360);
                var label = AddText(panel.transform, "Text", "", UiTextRole.Body);
                Stretch(label.rectTransform, new Vector2(48, 48), new Vector2(-48, -48));
                Save(panel.gameObject, Prefabs + name + ".prefab");
            }
            var progress = AddImage(null, "ProgressBar");
            Surface(progress, UiSurfaceRole.Track);
            progress.rectTransform.sizeDelta = new Vector2(720, 96);
            var fill = AddImage(progress.transform, "Fill");
            Stretch(fill.rectTransform, new Vector2(12, 12), new Vector2(-12, -12));
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = .5f;
            Surface(fill, UiSurfaceRole.Fill);
            Save(progress.gameObject, Prefabs + "ProgressBar.prefab");

            var sliderImage = AddImage(null, "Slider");
            sliderImage.rectTransform.sizeDelta = new Vector2(600, 144);
            Surface(sliderImage, UiSurfaceRole.Track);
            var slider = sliderImage.gameObject.AddComponent<Slider>();
            var sliderFill = AddImage(slider.transform, "Fill");
            Stretch(sliderFill.rectTransform, new Vector2(12, 48), new Vector2(-12, -48));
            Surface(sliderFill, UiSurfaceRole.Fill);
            var handle = AddImage(slider.transform, "Handle");
            handle.rectTransform.sizeDelta = new Vector2(80, 144); Surface(handle, UiSurfaceRole.Secondary);
            slider.fillRect = sliderFill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            Save(slider.gameObject, Prefabs + "Slider.prefab");

            var toggleImage = AddImage(null, "Toggle");
            toggleImage.rectTransform.sizeDelta = new Vector2(300, 144); Surface(toggleImage, UiSurfaceRole.Secondary);
            var toggle = toggleImage.gameObject.AddComponent<Toggle>();
            var check = AddImage(toggle.transform, "Selected"); Stretch(check.rectTransform, new Vector2(12, 12), new Vector2(-12, -12));
            Surface(check, UiSurfaceRole.Selection); toggle.graphic = check; toggle.targetGraphic = toggleImage;
            var toggleLabel = AddText(toggle.transform, "Label", "", UiTextRole.Emphasis);
            Stretch(toggleLabel.rectTransform, new Vector2(24, 12), new Vector2(-24, -12));
            Save(toggle.gameObject, Prefabs + "Toggle.prefab");

            var overlay = AddImage(null, "StaminaPurchaseConfirmation");
            Stretch(overlay.rectTransform); overlay.color = new Color(0, 0, 0, .58f);
            var view = overlay.gameObject.AddComponent<StaminaPurchaseConfirmationView>();
            var modal = AddImage(overlay.transform, "Panel");
            Surface(modal, UiSurfaceRole.Paper); Place(modal.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(888, 600));
            var message = AddText(modal.transform, "Message", "", UiTextRole.Body);
            Place(message.rectTransform, new Vector2(.5f, .6f), Vector2.zero, new Vector2(744, 240));
            var yes = AddButton(modal.transform, "ConfirmButton", "确认", true);
            Place((RectTransform)yes.transform, new Vector2(.5f, 0), new Vector2(0, 120), new Vector2(384, 144));
            var no = AddButton(modal.transform, "CancelButton", "取消", false);
            Place((RectTransform)no.transform, Vector2.one, new Vector2(-108, -96), new Vector2(168, 144));
            Set(view, "_messageText", message); Set(view, "_confirmButton", yes); Set(view, "_cancelButton", no);
            overlay.gameObject.SetActive(false);
            Save(overlay.gameObject, "Assets/Shared/UI/Resources/UI/StaminaPurchaseConfirmation.prefab");
        }

        private static RectTransform PrepareCanvas(Canvas canvas)
        {
            foreach (var camera in All<Camera>(canvas.gameObject.scene))
            {
                var fixedDisplay = camera.GetComponent("PortraitFixedDisplay");
                if (fixedDisplay != null) Object.DestroyImmediate(fixedDisplay);
                camera.rect = new Rect(0, 0, 1, 1);
            }
            foreach (var other in All<Canvas>(canvas.gameObject.scene))
            {
                var scaler = other.GetComponent<CanvasScaler>();
                if (scaler == null) continue;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            foreach (var script in All<MonoBehaviour>(canvas.gameObject.scene).ToArray())
            {
                if (script == null) continue;
                if (new[] { "MobileSafeAreaLayout", "WarehouseSafeArea", "SettingsSafeArea" }.Contains(script.GetType().Name))
                    Object.DestroyImmediate(script);
            }
            var safe = Find<RectTransform>(canvas.gameObject.scene, "SafeArea");
            if (safe == null) { safe = NewRect(canvas.transform, "SafeArea"); Stretch(safe); }
            Ensure<SafeAreaRect>(safe.gameObject);
            var content = NewRect(safe, "PageContent"); Stretch(content);
            foreach (Transform child in safe.Cast<Transform>().ToArray())
            {
                if (child == content) continue;
                child.SetParent(content, false);
            }
            foreach (Transform child in canvas.transform.Cast<Transform>().ToArray())
            {
                if (child == safe || child.name == "Background" || child.name == "MapPaper" || child.name == "Dimmer" ||
                    child.name.EndsWith("Overlay") || child.GetComponent<FullscreenCoverImage>() != null) continue;
                child.SetParent(content, false);
            }
            var layout = Ensure<ResponsivePageLayout>(canvas.gameObject);
            Canvas.ForceUpdateCanvases();
            layout.Configure(safe, content);
            return content;
        }

        private static void StyleScene(Scene scene)
        {
            foreach (var text in All<Text>(scene))
            {
                var role = text.GetComponentInParent<Button>() != null ? UiTextRole.Emphasis : UiTextRole.Body;
                if (new[] { "Title", "PageTitle", "ProcessTitle" }.Contains(text.name)) role = UiTextRole.Title;
                if (new[] { "StageLabel", "ProgressLabel", "FeedbackText", "DesignFeedbackText", "MapStatusText", "SelectedQuality", "SelectedScore" }.Contains(text.name)) role = UiTextRole.Caption;
                Ensure<UiTextStyle>(text.gameObject).Configure(role);
            }
            foreach (var button in All<Button>(scene))
            {
                if (button.GetComponent<Image>() == null) continue;
                if (scene.name != "Home" || !new[] { "WarehouseButton", "MapButton", "WorkshopButton" }.Contains(button.name))
                    Surface(button.GetComponent<Image>(), button.name.Contains("Confirm") || button.name.Contains("Save") || button.name == "OpenButton" || button.name == "WarehouseButton" ? UiSurfaceRole.Primary : UiSurfaceRole.Secondary);
                Ensure<UiPressFeedback>(button.gameObject);
                if (button.name != "SelectButton" && button.name != "Choose")
                {
                    var rect = (RectTransform)button.transform;
                    rect.sizeDelta = new Vector2(Mathf.Max(144, rect.sizeDelta.x), Mathf.Max(144, rect.sizeDelta.y));
                }
                foreach (var label in button.GetComponentsInChildren<Text>(true)) label.raycastTarget = false;
            }
            foreach (var image in All<Image>(scene))
            {
                if (new[] { "InstructionPanel", "StoneIntroductionPanel", "WarehousePanel", "DetailPanel", "RecordsPanel", "SettingsPanel", "SettlementPanel", "MapDescriptionPanel", "ConfirmPanel", "MarketPanel" }.Contains(image.name))
                    Surface(image, UiSurfaceRole.Paper);
                if (new[] { "ProgressTrack", "MiningProgressBar", "ProgressOuterFrame", "OuterFrame" }.Contains(image.name)) Surface(image, UiSurfaceRole.Track);
                if (new[] { "ProgressFill", "Fill" }.Contains(image.name) && image.type == Image.Type.Filled) Surface(image, UiSurfaceRole.Fill);
            }
            foreach (var slider in All<Slider>(scene))
            {
                if (slider.targetGraphic is Image target) Surface(target, UiSurfaceRole.Secondary);
                if (slider.fillRect != null && slider.fillRect.GetComponent<Image>() is Image fill) Surface(fill, UiSurfaceRole.Fill);
            }
            foreach (var toggle in All<Toggle>(scene))
            {
                if (toggle.targetGraphic is Image target) Surface(target, UiSurfaceRole.Secondary);
                if (toggle.graphic is Image check) Surface(check, UiSurfaceRole.Selection);
            }
        }

        private static void Home(Scene s, RectTransform c)
        {
            Position(s, c, "TopStatusRow", new Vector2(.5f, 1), new Vector2(0, -120), new Vector2(984, 144));
            Position(s, c, "TopActionColumn", new Vector2(1, 1), new Vector2(-144, -384), new Vector2(192, 336));
            Position(s, c, "BottomNavigationRow", new Vector2(.5f, 0), new Vector2(0, 240), new Vector2(936, 384));
            foreach (var name in new[] { "MoneyStatus", "StaminaStatus" })
            {
                var rect = Find<RectTransform>(s, name);
                if (rect != null) rect.sizeDelta = new Vector2(480, 144);
            }
        }
        private static void Settings(Scene s, RectTransform c)
        {
            var panel = Position(s, c, "SettingsPanel", new Vector2(.5f, .5f), new Vector2(0, -24), new Vector2(984, 1392));
            Back(s, c, "BackButton"); Bottom(s, c, "SaveButton");
            Position(s, panel, "PageTitle", new Vector2(.5f, 1), new Vector2(0, -96), new Vector2(720, 96));
            Position(s, panel, "AudioGroup", new Vector2(.5f, 1), new Vector2(0, -420), new Vector2(888, 456));
            Position(s, panel, "LanguageGroup", new Vector2(.5f, .5f), new Vector2(0, -156), new Vector2(888, 288));
            Position(s, panel, "HapticsRow", new Vector2(.5f, 0), new Vector2(0, 216), new Vector2(840, 144));
        }
        private static void Warehouse(Scene s, RectTransform c)
        {
            var panel = Position(s, c, "WarehousePanel", new Vector2(.5f, .5f), new Vector2(0, -12), new Vector2(984, 1464));
            Position(s, panel, "Title", new Vector2(.5f, 1), new Vector2(0, -84), new Vector2(840, 96));
            var tabs = Position(s, panel, "CategoryTabs", new Vector2(.5f, 1), new Vector2(0, -228), new Vector2(888, 144));
            var row = tabs.GetComponent<HorizontalLayoutGroup>();
            if (row != null) { row.spacing = 12; row.childControlHeight = true; row.childControlWidth = true; row.childForceExpandWidth = true; }
            var viewport = Position(s, panel, "InventoryViewport", new Vector2(.5f, .5f), new Vector2(0, -120), new Vector2(864, 1080));
            var scroll = viewport.GetComponent<ScrollRect>() ?? panel.GetComponent<ScrollRect>();
            if (scroll != null) { scroll.horizontal = false; scroll.vertical = true; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; }
            Position(s, panel, "InventoryScrollbar", new Vector2(1, .5f), new Vector2(-24, -120), new Vector2(24, 1080));
            var grid = All<GridLayoutGroup>(s).FirstOrDefault(g => g.name == "Content");
            if (grid != null) Ensure<ResponsiveInventoryGrid>(grid.gameObject).Configure(viewport);
            Back(s, c, "ReturnButton"); Bottom(s, c, "OpenButton");
            Position(s, c, "FeedbackText", new Vector2(.5f, 0), new Vector2(0, 264), new Vector2(888, 96));
            Modal(s, "DetailPanel", "CloseButton", new Vector2(936, 1488));
        }
        private static void Orders(Scene s, RectTransform c)
        {
            Back(s, c, "ReturnButton"); Bottom(s, c, "RecordsButton");
            Position(s, c, "PageTitle", new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(480, 96));
            Position(s, c, "FeedbackText", new Vector2(.5f, 1), new Vector2(0, -252), new Vector2(888, 96));
            var viewport = Position(s, c, "OrdersViewport", new Vector2(.5f, .5f), new Vector2(0, -24), new Vector2(984, 1392));
            var rect = viewport.GetComponent<ScrollRect>();
            if (rect != null) { rect.horizontal = false; rect.vertical = true; }
            foreach (var card in All<InkStone.SceneModules.Order.OrderCardView>(s)) StyleOrderCard(card.gameObject);
            Modal(s, "RecordsPanel", "CloseButton", new Vector2(936, 1392));
        }
        private static void Selection(Scene s, RectTransform c)
        {
            Back(s, c, "BackButton"); Bottom(s, c, "ConfirmButton", 228); Bottom(s, c, "ContinueButton", -228);
            Position(s, c, "Title", new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(480, 96));
            Position(s, c, "StoneOrbit", new Vector2(.5f, .66f), Vector2.zero, new Vector2(984, 660));
            var panel = Position(s, c, "StoneIntroductionPanel", new Vector2(.5f, .29f), Vector2.zero, new Vector2(984, 528));
            Position(s, panel, "SelectedName", new Vector2(.5f, 1), new Vector2(0, -84), new Vector2(840, 72));
            Position(s, panel, "SelectedQuality", new Vector2(.25f, 1), new Vector2(0, -168), new Vector2(360, 60));
            Position(s, panel, "SelectedScore", new Vector2(.72f, 1), new Vector2(0, -168), new Vector2(432, 60));
            ScrollText(s, panel, "SelectedDescription", new Vector2(0, -324), new Vector2(840, 216));
            Position(s, c, "Feedback", new Vector2(.5f, 0), new Vector2(0, 264), new Vector2(888, 84));
        }
        private static void Design(Scene s, RectTransform c)
        {
            Back(s, c, "ReturnButton"); Bottom(s, c, "ConfirmButton");
            var panel = Position(s, c, "InstructionPanel", new Vector2(.5f, .28f), Vector2.zero, new Vector2(984, 432));
            ScrollText(s, panel, "InstructionText", Vector2.zero, new Vector2(840, 336));
            Position(s, c, "DesignFeedbackText", new Vector2(.5f, 0), new Vector2(0, 264), new Vector2(888, 96));
            var area = NewRect(c, "OrbitWorkArea");
            Place(area, new Vector2(.5f, .66f), Vector2.zero, new Vector2(984, 720));
            var stack = All<Transform>(s).FirstOrDefault(t => t.GetComponent("DesignCardStack") != null);
            if (stack != null)
            {
                var composition = new GameObject("DesignWorldComposition").transform;
                stack.SetParent(composition, true);
                Ensure<WorldCompositionFit>(composition.gameObject).Configure(area, All<Camera>(s).First(), composition, new Vector2(-.6f, 1.5f), new Vector2(11, 8));
            }
        }
        private static void Map(Scene s, RectTransform c)
        {
            Back(s, c, "ReturnButton"); Bottom(s, c, "OpenMinesButton");
            var panel = Position(s, c, "MapDescriptionPanel", new Vector2(.5f, 0), new Vector2(0, 504), new Vector2(984, 384));
            Position(s, panel, "InfoHeading", new Vector2(.5f, 1), new Vector2(0, -72), new Vector2(840, 72));
            Position(s, panel, "MapDescriptionText", new Vector2(.5f, .46f), Vector2.zero, new Vector2(840, 168));
            Position(s, panel, "MapStatusText", new Vector2(.5f, 0), new Vector2(0, 48), new Vector2(840, 60));
        }
        private static void Quarry(Scene s, RectTransform c)
        {
            Back(s, c, "ReturnButton"); Bottom(s, c, "OpenMaterialSelectionButton");
            // Top-right belongs to the settings overlay button; keep stamina centered in the top bar.
            Position(s, c, "StaminaStatus", new Vector2(.5f, 1), new Vector2(0, -120), new Vector2(456, 144));
            // World-space mining composition is intentionally untouched.
        }
        private static void Carving(Scene s, RectTransform c)
        {
            Back(s, c, "ReturnButton"); Bottom(s, c, "ActionButton");
            WorkArea(s, c, false, false);
        }
        private static void Scratch(Scene s, RectTransform c, bool vertical)
        {
            Back(s, c, "ReturnButton");
            WorkArea(s, c, vertical, !vertical);
            Position(s, c, "ProgressTrack", vertical ? new Vector2(1, .5f) : new Vector2(.5f, 1),
                vertical ? new Vector2(-96, -24) : new Vector2(0, -360), vertical ? new Vector2(72, 720) : new Vector2(792, 72));
            Position(s, c, "ProgressLabel", vertical ? new Vector2(1, .5f) : new Vector2(.5f, 1),
                vertical ? new Vector2(-96, 384) : new Vector2(0, -432), new Vector2(144, 72));
            Position(s, c, "InstructionLabel", new Vector2(.5f, 0), new Vector2(0, 192), new Vector2(888, 144));
        }
        private static void WorkArea(Scene s, RectTransform c, bool rightBar, bool topBar)
        {
            Position(s, c, "ProcessTitle", new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(480, 96));
            Position(s, c, "Title", new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(480, 96));
            Position(s, c, "StageLabel", new Vector2(.5f, 1), new Vector2(0, -240), new Vector2(840, 72));
            var work = Find<RectTransform>(s, "StoneWorkArea");
            if (work == null) return;
            work.SetParent(c, false);
            work.anchorMin = new Vector2(0, 0); work.anchorMax = Vector2.one;
            work.offsetMin = new Vector2(48, 336);
            work.offsetMax = new Vector2(rightBar ? -192 : -48, topBar ? -528 : -336);
        }
        private static void Settlement(Scene s, RectTransform c)
        {
            var panel = Position(s, c, "SettlementPanel", new Vector2(.5f, .5f), Vector2.zero, new Vector2(984, 1392));
            Position(s, panel, "FinishedPreviewCard", new Vector2(.5f, 1), new Vector2(0, -360), new Vector2(840, 624));
            Position(s, panel, "FinishedInkstoneVisual", new Vector2(.5f, .5f), Vector2.zero, new Vector2(744, 528));
            Position(s, panel, "InkstoneNameText", new Vector2(.5f, .5f), new Vector2(0, -48), new Vector2(840, 96));
            Position(s, panel, "QualityText", new Vector2(.5f, .5f), new Vector2(0, -180), new Vector2(840, 84));
            Position(s, panel, "ValueText", new Vector2(.5f, .5f), new Vector2(0, -288), new Vector2(840, 84));
            Position(s, panel, "DetailText", new Vector2(.5f, .5f), new Vector2(0, -432), new Vector2(840, 168));
            Back(s, c, "ReturnButton"); Bottom(s, c, "WarehouseButton");
        }

        private static void MigrateItemPrefabs()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/SceneModules/Order", "Assets/SceneModules/Warehouse" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var label in prefab.GetComponentsInChildren<Text>(true)) Ensure<UiTextStyle>(label.gameObject).Configure(UiTextRole.Caption);
                    if (prefab.GetComponent<InkStone.SceneModules.Order.OrderCardView>() != null) StyleOrderCard(prefab);
                    foreach (var image in prefab.GetComponentsInChildren<Image>(true))
                    {
                        if (new[] { "Frame", "Selection", "Selected", "SelectionHighlight" }.Contains(image.name))
                            Surface(image, image.name == "Frame" ? UiSurfaceRole.Paper : UiSurfaceRole.Selection);
                    }
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
        }
        private static void StyleOrderCard(GameObject card)
        {
            var view = card.GetComponent<InkStone.SceneModules.Order.OrderCardView>();
            foreach (var property in new[] { "normalCardSprite", "availableCardSprite", "unavailableCardSprite" }) Set(view, property, UiTheme.Current.Paper);
            Surface(card.GetComponent<Image>(), UiSurfaceRole.Paper);
            var serialized = new SerializedObject(view);
            var layout = Ensure<ResponsiveOrderCard>(card);
            foreach (var pair in new[] { ("title", "titleText"), ("description", "descriptionText"), ("requirement", "requirementText"), ("availability", "availabilityText"), ("reward", "rewardText") })
            {
                var text = (Text)serialized.FindProperty(pair.Item2).objectReferenceValue;
                Set(layout, pair.Item1, text);
                Ensure<UiTextStyle>(text.gameObject).Configure(pair.Item1 == "title" ? UiTextRole.Emphasis : UiTextRole.Caption);
                text.alignment = TextAnchor.UpperLeft;
            }
            var submit = (Button)serialized.FindProperty("submitButton").objectReferenceValue;
            Set(layout, "submit", submit.transform); Surface(submit.GetComponent<Image>(), UiSurfaceRole.Primary);
            Ensure<UiPressFeedback>(submit.gameObject);
            foreach (var text in submit.GetComponentsInChildren<Text>(true)) Ensure<UiTextStyle>(text.gameObject).Configure(UiTextRole.Emphasis);
            var element = Ensure<LayoutElement>(card); element.preferredHeight = 440; element.minHeight = 440;
        }

        private static void AuthorShop(Scene s)
        {
            var root = All<ShopPageSceneRoot>(s).Single();
            var data = new SerializedObject(root);
            var canvasObject = new GameObject("ShopPageCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var background = AddImage(canvas.transform, "Background");
            background.sprite = data.FindProperty("backgroundSprite").objectReferenceValue as Sprite;
            SceneModuleViewport.EnsureCover(background);
            var safe = NewRect(canvas.transform, "SafeArea"); Stretch(safe);
            AddText(safe, "PageTitle", "集市", UiTextRole.Title);
            var status = AddText(safe, "Status", "", UiTextRole.Caption);
            var tabs = NewRect(safe, "CategoryTabs");
            var tabRow = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); tabRow.spacing = 24; tabRow.childForceExpandWidth = true; tabRow.childControlWidth = true; tabRow.childControlHeight = true;
            var ink = AddButton(tabs, "InkstoneTab", "砚台", false);
            var viewportImage = AddImage(safe, "ProductsViewport"); viewportImage.color = new Color(1, 1, 1, .01f);
            viewportImage.gameObject.AddComponent<RectMask2D>();
            var scroll = viewportImage.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
            var products = NewRect(viewportImage.transform, "Products");
            products.anchorMin = new Vector2(0, 1); products.anchorMax = Vector2.one; products.pivot = new Vector2(.5f, 1);
            products.sizeDelta = Vector2.zero;
            var grid = products.gameObject.AddComponent<GridLayoutGroup>(); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2; grid.cellSize = new Vector2(456, 360); grid.spacing = new Vector2(24, 24);
            products.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = products; scroll.viewport = viewportImage.rectTransform;
            var product = AddImage(null, "ShopProduct"); Surface(product, UiSurfaceRole.Paper); product.rectTransform.sizeDelta = grid.cellSize;
            var view = product.gameObject.AddComponent<ShopProductView>();
            var choose = product.gameObject.AddComponent<Button>(); choose.targetGraphic = product;
            var selection = AddImage(product.transform, "Selection"); Surface(selection, UiSurfaceRole.Selection); Stretch(selection.rectTransform); selection.raycastTarget = false;
            var thumb = AddImage(product.transform, "Thumbnail"); thumb.preserveAspect = true; thumb.raycastTarget = false;
            Place(thumb.rectTransform, new Vector2(.5f, .66f), Vector2.zero, new Vector2(360, 204));
            var name = AddText(product.transform, "Name", "", UiTextRole.Caption); Place(name.rectTransform, new Vector2(.5f, .27f), Vector2.zero, new Vector2(408, 60));
            var value = AddText(product.transform, "Value", "", UiTextRole.Caption); Place(value.rectTransform, new Vector2(.5f, .11f), Vector2.zero, new Vector2(408, 60));
            Set(view, "thumbnail", thumb); Set(view, "selection", selection); Set(view, "nameText", name); Set(view, "valueText", value); Set(view, "chooseButton", choose);
            var productPath = "Assets/SceneModules/Shop/Prefabs/ShopProduct.prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(productPath));
            PrefabUtility.SaveAsPrefabAsset(product.gameObject, productPath); Object.DestroyImmediate(product.gameObject);
            var productAsset = AssetDatabase.LoadAssetAtPath<ShopProductView>(productPath);
            var list = data.FindProperty("slots"); list.arraySize = 6;
            for (var i = 0; i < 6; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = ((GameObject)PrefabUtility.InstantiatePrefab(productAsset.gameObject, products)).GetComponent<ShopProductView>();
            data.ApplyModifiedPropertiesWithoutUndo();
            var empty = AddText(viewportImage.transform, "Empty", "", UiTextRole.Body); Stretch(empty.rectTransform, new Vector2(48, 48), new Vector2(-48, -48));
            var sell = AddButton(safe, "Sell", "出售", true); var back = AddButton(safe, "Return", "返回", false);
            var overlay = AddImage(safe, "ConfirmSaleLayer"); Stretch(overlay.rectTransform); overlay.color = new Color(0, 0, 0, .58f);
            var panel = AddImage(overlay.transform, "ConfirmPanel"); Surface(panel, UiSurfaceRole.Paper);
            Place(panel.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(888, 624));
            var body = AddText(panel.transform, "Body", "", UiTextRole.Body); Place(body.rectTransform, new Vector2(.5f, .62f), Vector2.zero, new Vector2(744, 240));
            var confirm = AddButton(panel.transform, "Confirm", "确认出售", true); Place((RectTransform)confirm.transform, new Vector2(.5f, 0), new Vector2(0, 120), new Vector2(384, 144));
            var cancel = AddButton(panel.transform, "Close", "关闭", false); Place((RectTransform)cancel.transform, Vector2.one, new Vector2(-108, -96), new Vector2(168, 144));
            overlay.gameObject.SetActive(false);
            Set(root, "products", products); Set(root, "productPrefab", productAsset); Set(root, "emptyText", empty); Set(root, "statusText", status);
            Set(root, "sellButton", sell); Set(root, "backButton", back); Set(root, "inkstoneTab", ink);
            Set(root, "confirmationLayer", overlay.gameObject); Set(root, "confirmationText", body); Set(root, "confirmButton", confirm); Set(root, "cancelButton", cancel);
        }
        private static void Shop(Scene s, RectTransform c)
        {
            Back(s, c, "Return"); Bottom(s, c, "Sell");
            Position(s, c, "PageTitle", new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(480, 96));
            Position(s, c, "Status", new Vector2(.5f, 1), new Vector2(0, -228), new Vector2(888, 72));
            Position(s, c, "CategoryTabs", new Vector2(.5f, 1), new Vector2(0, -372), new Vector2(936, 144));
            Position(s, c, "ProductsViewport", new Vector2(.5f, .5f), new Vector2(0, -120), new Vector2(936, 1152));
        }

        private static void ScrollText(Scene s, RectTransform parent, string name, Vector2 offset, Vector2 size)
        {
            var label = Find<Text>(s, name); if (label == null) return;
            var viewport = NewRect(parent, name + "Viewport"); Place(viewport, new Vector2(.5f, .5f), offset, size);
            var mask = viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            label.transform.SetParent(viewport, false);
            label.rectTransform.anchorMin = new Vector2(0, 1); label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.pivot = new Vector2(.5f, 1); label.rectTransform.anchoredPosition = Vector2.zero; label.rectTransform.sizeDelta = Vector2.zero;
            label.alignment = TextAnchor.UpperLeft; label.verticalOverflow = VerticalWrapMode.Overflow;
            var fitter = Ensure<ContentSizeFitter>(label.gameObject); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = label.rectTransform; scroll.viewport = viewport;
            // A transparent raycast surface permits scrolling without intercepting the carousel above.
            var image = viewport.gameObject.AddComponent<Image>(); image.color = new Color(1, 1, 1, .001f);
        }
        private static void Modal(Scene s, string panelName, string closeName, Vector2 size)
        {
            var panel = Find<RectTransform>(s, panelName); if (panel == null) return;
            Place(panel, new Vector2(.5f, .5f), Vector2.zero, size);
            var close = panel.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == closeName);
            if (close != null) Place((RectTransform)close.transform, Vector2.one, new Vector2(-120, -96), new Vector2(192, 144));
        }
        private static void Back(Scene s, RectTransform c, string name) => Position(s, c, name, new Vector2(0, 1), new Vector2(168, -120), new Vector2(240, 144));
        private static void Bottom(Scene s, RectTransform c, string name, float x = 0) => Position(s, c, name, new Vector2(.5f, 0), new Vector2(x, 120), new Vector2(408, 144));
        private static RectTransform Position(Scene s, RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rect = Find<RectTransform>(s, name); if (rect == null) return null;
            rect.SetParent(parent, false); Place(rect, anchor, pos, size); return rect;
        }
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = pos; rect.sizeDelta = size; rect.localScale = Vector3.one;
        }
        private static void Stretch(RectTransform rect, Vector2 min = default, Vector2 max = default)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = min; rect.offsetMax = max; }
        private static RectTransform NewRect(Transform parent, string name)
        { var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); if (parent != null) rect.SetParent(parent, false); return rect; }
        private static Image AddImage(Transform parent, string name) => NewRect(parent, name).gameObject.AddComponent<Image>();
        private static Text AddText(Transform parent, string name, string value, UiTextRole role)
        {
            var text = NewRect(parent, name).gameObject.AddComponent<Text>(); text.text = value; text.alignment = TextAnchor.MiddleCenter;
            LocalizedText.Set(text, value);
            Ensure<UiTextStyle>(text.gameObject).Configure(role); return text;
        }
        private static Button AddButton(Transform parent, string name, string label, bool primary)
        {
            var image = AddImage(parent, name); var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            Surface(image, primary ? UiSurfaceRole.Primary : UiSurfaceRole.Secondary); Ensure<UiPressFeedback>(button.gameObject);
            var text = AddText(image.transform, "Label", label, UiTextRole.Emphasis); Stretch(text.rectTransform, new Vector2(24, 12), new Vector2(-24, -12));
            return button;
        }
        private static void Surface(Image image, UiSurfaceRole role) { if (image != null) Ensure<UiSurfaceStyle>(image.gameObject).Configure(role); }
        private static T Ensure<T>(GameObject owner) where T : Component => owner.GetComponent<T>() ?? owner.AddComponent<T>();
        private static T[] All<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        private static T Find<T>(Scene s, string name) where T : Component => All<T>(s).FirstOrDefault(c => c.name == name);
        private static void Set(Object owner, string property, Object value)
        {
            var data = new SerializedObject(owner); var field = data.FindProperty(property);
            if (field == null) throw new InvalidOperationException(owner.name + ": missing field " + property);
            field.objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Save(GameObject owner, string path)
        {
            InkStone.Shared.Editor.AuthoredUiControlArt.ApplySharedPrefab(owner);
            PrefabUtility.SaveAsPrefabAsset(owner, path);
            Object.DestroyImmediate(owner);
        }
    }
}
#endif
