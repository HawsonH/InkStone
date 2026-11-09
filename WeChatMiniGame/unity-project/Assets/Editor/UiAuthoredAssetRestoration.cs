#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using InkStone.SceneModules.Order;
using InkStone.SceneModules.Warehouse;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Editor
{
    /// <summary>
    /// Restores authored v0.4 control art without changing scene hierarchy or layout.
    /// The responsive layout and interaction components remain in place.
    /// </summary>
    public static class UiAuthoredAssetRestoration
    {
        private const string Home = "Assets/SceneModules/Home/Scenes/Home.unity";
        private const string Settings = "Assets/SceneModules/Settings/Scenes/Settings.unity";
        private const string Warehouse = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";
        private const string Order = "Assets/SceneModules/Order/Scenes/Order.unity";
        private const string Selection = "Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity";
        private const string Design = "Assets/SceneModules/Design/Scenes/Design.unity";
        private const string Map = "Assets/SceneModules/Map/Scenes/Map.unity";
        private const string Quarry = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";
        private const string Carving = "Assets/SceneModules/Carving/Scenes/Carving.unity";
        private const string Polishing = "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity";
        private const string Waxing = "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity";
        private const string Settlement = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";
        private const string Shop = "Assets/SceneModules/Shop/Scenes/Shop.unity";

        private const string CraftArt = "Assets/SceneModules/CraftPresentation/Art/UIv04/";
        private const string SelectionArt = "Assets/SceneModules/MaterialSelection/Art/StoneSelection/";

        [MenuItem("InkStone/UI/Restore Authored v0.4 Controls")]
        public static void Restore()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                RestorePrefabs();
                foreach (var path in new[] { Home, Settings, Warehouse, Order, Selection, Design, Map, Quarry, Carving, Polishing, Waxing, Settlement, Shop })
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    RestoreScene(scene);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                RestoreCraftFallbackCatalog();
                AssetDatabase.SaveAssets();
                Debug.Log("Restored authored v0.4 control assets while preserving responsive layouts and feedback systems.");
            }
            finally
            {
                if (setup.Any(entry => entry.isLoaded && !string.IsNullOrEmpty(entry.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity", OpenSceneMode.Single);
            }
        }

        public static void RestoreFromCommandLine() => Restore();

        private static void RestoreScene(Scene scene)
        {
            switch (scene.name)
            {
                case "Home": RestoreHome(scene); break;
                case "Settings": RestoreSettings(scene); break;
                case "Warehouse": RestoreWarehouse(scene); break;
                case "Order": RestoreOrder(scene); break;
                case "MaterialSelection": RestoreSelection(scene); break;
                case "Design": RestoreDesign(scene); break;
                case "Map": RestoreMap(scene); break;
                case "Quarry": RestoreQuarry(scene); break;
                case "Carving": RestoreCarving(scene); break;
                case "Polishing": RestoreScratch(scene, true); break;
                case "Waxing": RestoreScratch(scene, false); break;
                case "Settlement": RestoreSettlement(scene); break;
                case "Shop": RestoreShop(scene); break;
            }
            InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
        }

        private static void RestoreHome(Scene scene)
        {
            const string art = "Assets/SceneModules/Home/Art/UIv04/";
            Apply(scene, "Background", art + "home_v04_background.png", false, false);
            Apply(scene, "MoneyStatus", art + "status_money.png", true, false);
            Apply(scene, "StaminaStatus", art + "status_stamina.png", true, false);
            Apply(scene, "SettingsButton", art + "button_settings.png", true, false);
            Apply(scene, "OrderButton", art + "button_orders.png", true, false);
            Apply(scene, "WarehouseButton", art + "card_warehouse.png", true, false);
            Apply(scene, "MapButton", art + "card_map.png", true, false);
            Apply(scene, "WorkshopButton", art + "card_workshop.png", true, false);
            RemoveChildren(scene, "MoneyStatus", "StatusIcon");
            RestoreStaminaFill(scene, "StaminaStatus");
        }

        private static void RestoreSettings(Scene scene)
        {
            const string art = "Assets/SceneModules/Settings/Art/UIv04/";
            Apply(scene, "SettingsPanel", art + "settings_main_panel.png", true, true);
            Apply(scene, "MusicIcon", art + "music_icon.png", true, false);
            Apply(scene, "SoundEffectsIcon", art + "effects_icon.png", true, false);
            Apply(scene, "MusicSliderFrame", art + "music_value_bar.png", false, true);
            Apply(scene, "SoundEffectsSliderFrame", art + "effects_value_bar.png", false, true);
            Apply(scene, "BackButton", art + "button_return.png", true, false);
            Apply(scene, "SaveButton", art + "button_save.png", true, false);
            RestoreSlider(scene, "MusicVolumeSlider");
            RestoreSlider(scene, "SoundEffectsVolumeSlider");
            RestoreToggle(scene, "ChineseLanguageToggle");
            RestoreToggle(scene, "EnglishLanguageToggle");
        }

        private static void RestoreWarehouse(Scene scene)
        {
            const string art = "Assets/SceneModules/Warehouse/Art/UIv04/";
            Apply(scene, "WarehouseBackground", art + "warehouse_v04_background.png", false, false);
            Apply(scene, "WarehousePanel", art + "warehouse_v04_panel.png", true, true);
            Apply(scene, "Category_Stone", art + "tab_stack.png", true, false);
            Apply(scene, "Category_InProgressInkstone", art + "tab_link.png", true, false);
            Apply(scene, "Category_FinishedInkstone", art + "tab_grid.png", true, false);
            Apply(scene, "ReturnButton", art + "button_return.png", true, false);
            Apply(scene, "OpenButton", art + "tab_chest.png", true, false);
            Apply(scene, "DetailPanel", art + "warehouse_v04_panel.png", true, true);
            Apply(scene, "SaleButton", art + "tab_chest.png", true, false);
            Apply(scene, "CloseButton", art + "button_return.png", true, false);
            foreach (var slot in All<WarehouseItemSlotView>(scene)) RestoreWarehouseSlot(slot.gameObject);
        }

        private static void RestoreOrder(Scene scene)
        {
            const string art = "Assets/SceneModules/Order/Art/UIv04/";
            Apply(scene, "Background", art + "order_v04_background.png", false, false);
            Apply(scene, "RecordsButton", art + "button_records.png", true, false);
            Apply(scene, "ReturnButton", art + "button_return.png", true, false);
            Apply(scene, "RecordsPanel", art + "order_card.png", false, true);
            Apply(scene, "CloseButton", art + "button_return.png", true, false);
            foreach (var card in All<OrderCardView>(scene)) RestoreOrderCard(card.gameObject);
        }

        private static void RestoreSelection(Scene scene)
        {
            Apply(scene, "Background", SelectionArt + "workshop_background.png", false, false);
            Apply(scene, "StoneIntroductionPanel", SelectionArt + "main_stone_selection_panel.png", true, true);
            Apply(scene, "BackButton", SelectionArt + "button_return.png", true, false);
            Apply(scene, "ConfirmButton", SelectionArt + "button_enter_design.png", true, false);
            Apply(scene, "ContinueButton", SelectionArt + "button_continue.png", true, false);
        }

        private static void RestoreDesign(Scene scene)
        {
            Apply(scene, "InstructionPanel", SelectionArt + "main_stone_selection_panel.png", true, true);
            Apply(scene, "ReturnButton", "Assets/SceneModules/Design/Art/UIv04/button_return.png", true, false);
            Apply(scene, "ConfirmButton", "Assets/SceneModules/Design/Art/UIv04/button_start.png", true, false);
        }

        private static void RestoreMap(Scene scene)
        {
            Apply(scene, "MapDescriptionPanel", "Assets/SceneModules/Map/Art/map_notes_panel_v04.png", false, true);
            Apply(scene, "ReturnButton", "Assets/SceneModules/Map/Art/button_return_v04.png", true, false);
            Apply(scene, "OpenMinesButton", "Assets/SceneModules/Map/Art/button_enter_v04.png", true, false);
        }

        private static void RestoreQuarry(Scene scene)
        {
            Apply(scene, "ReturnButton", "Assets/SceneModules/Quarry/Art/button_return_v04.png", true, false);
            Apply(scene, "OpenMaterialSelectionButton", CraftArt + "button_flag_action.png", true, false);
            Apply(scene, "QuarryCharge", CraftArt + "progress_arrow_horizontal.png", false, true);
            Apply(scene, "QuarryProgress", CraftArt + "progress_arrow_horizontal.png", false, true);
            RestoreProgressFill(scene, "QuarryCharge", CraftArt + "progress_arrow_horizontal_alt.png");
            RestoreProgressFill(scene, "QuarryProgress", CraftArt + "progress_arrow_horizontal_alt.png");
            Apply(scene, "StaminaStatus", "Assets/SceneModules/Home/Art/UIv04/status_stamina.png", true, false);
            RemoveChildren(scene, "StaminaStatus", "StatusIcon");
            RestoreStaminaFill(scene, "StaminaStatus");
        }

        private static void RestoreCarving(Scene scene)
        {
            Apply(scene, "ReturnButton", "Assets/SceneModules/Carving/Art/UIv04/button_return.png", true, false);
            Apply(scene, "ActionButton", CraftArt + "button_flag_action.png", true, false);
        }

        private static void RestoreScratch(Scene scene, bool polishing)
        {
            var background = polishing
                ? "Assets/SceneModules/PolishingWaxing/Art/UIv04/polishing_background.png"
                : "Assets/SceneModules/PolishingWaxing/Art/UIv04/waxing_background.png";
            Apply(scene, "ProcessInstructionPanel", SelectionArt + "main_stone_selection_panel.png", true, true);
            Apply(scene, "ReturnButton", CraftArt + "button_return.png", true, false);
            Apply(scene, "ProgressTrack", polishing ? CraftArt + "progress_arrow_horizontal.png" : CraftArt + "progress_brush_vertical.png", false, false);
            Apply(scene, "ProgressOuterFrame", CraftArt + "progress_brush_vertical.png", false, false);
            RestoreProgressFill(scene, "ProgressTrack", polishing ? CraftArt + "progress_arrow_horizontal_alt.png" : CraftArt + "progress_brush_fill.png");
            ApplySpriteRenderer(scene, "Background", background);
        }

        private static void RestoreSettlement(Scene scene)
        {
            const string art = "Assets/SceneModules/Settlement/Art/UIv04/";
            Apply(scene, "SettlementPanel", art + "results_main_panel.png", true, true);
            Apply(scene, "FinishedPreviewCard", art + "finished_card_neutral.png", true, true);
            Apply(scene, "ReturnButton", art + "button_return.png", true, false);
            Apply(scene, "WarehouseButton", art + "button_view_finished.png", true, false);
            Apply(scene, "FeedbackPanel", SelectionArt + "main_stone_selection_panel.png", true, true);
        }

        private static void RestoreShop(Scene scene)
        {
            const string art = "Assets/SceneModules/Shop/Art/";
            Apply(scene, "Background", art + "backgrounds/market_street_background.png", false, false);
            Apply(scene, "ConfirmPanel", art + "frames/market_panel.png", true, true);
            Apply(scene, "Return", CraftArt + "button_return.png", true, false);
            Apply(scene, "Sell", CraftArt + "button_flag_action.png", true, false);
            Apply(scene, "Confirm", CraftArt + "button_flag_action.png", true, false);
            Apply(scene, "Close", CraftArt + "button_return.png", true, false);
            foreach (var image in All<Image>(scene).Where(image => image.name == "ShopProduct"))
                Apply(image, art + "frames/card_back_left_upper.png", true, true);
        }

        private static void RestorePrefabs()
        {
            RestorePrefab("Assets/SceneModules/Warehouse/Prefabs/WarehouseItemSlot.prefab", RestoreWarehouseSlot);
            RestorePrefab("Assets/SceneModules/Order/Prefabs/OrderCard.prefab", RestoreOrderCard);
            RestorePrefab("Assets/SceneModules/Shop/Prefabs/ShopProduct.prefab", owner =>
                Apply(owner.GetComponent<Image>(), "Assets/SceneModules/Shop/Art/frames/card_back_left_upper.png", true, true));
            RestorePrefab("Assets/Shared/UI/Resources/UI/StaminaPurchaseConfirmation.prefab", RestorePurchaseDialog);
            foreach (var name in new[] { "Slider", "Toggle", "ProgressBar" })
                RestorePrefab("Assets/Shared/UI/Prefabs/" + name + ".prefab", InkStone.Shared.Editor.AuthoredUiControlArt.ApplySharedPrefab);
        }

        private static void RestoreWarehouseSlot(GameObject owner)
        {
            const string slot = "Assets/SceneModules/Warehouse/Art/UIv04/warehouse_v04_slot.png";
            Apply(owner.GetComponent<Image>(), slot, true, true);
            var selection = owner.transform.Find("Selection")?.GetComponent<Image>();
            Apply(selection, slot, true, true);
            if (selection != null)
            {
                selection.fillCenter = false;
                selection.color = new Color(1f, .72f, .22f, .65f);
            }
        }

        private static void RestoreOrderCard(GameObject owner)
        {
            const string card = "Assets/SceneModules/Order/Art/UIv04/order_card.png";
            const string submit = "Assets/SceneModules/Order/Art/UIv04/button_submit.png";
            Apply(owner.GetComponent<Image>(), card, false, true);
            Apply(owner.transform.Find("SubmitButton")?.GetComponent<Image>(), submit, true, false);
            var view = owner.GetComponent<OrderCardView>();
            if (view == null) return;
            var serialized = new SerializedObject(view);
            var sprite = Load(card);
            foreach (var property in new[] { "normalCardSprite", "availableCardSprite", "unavailableCardSprite" })
                serialized.FindProperty(property).objectReferenceValue = sprite;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RestorePurchaseDialog(GameObject owner)
        {
            Apply(owner.transform.Find("Panel")?.GetComponent<Image>(), SelectionArt + "main_stone_selection_panel.png", true, true);
            Apply(owner.transform.Find("Panel/ConfirmButton")?.GetComponent<Image>(), CraftArt + "button_flag_action.png", true, false);
            Apply(owner.transform.Find("Panel/CancelButton")?.GetComponent<Image>(), CraftArt + "button_return.png", true, false);
        }

        private static void RestoreCraftFallbackCatalog()
        {
            const string path = "Assets/SceneModules/CraftPresentation/Resources/HandmakeInkstone/UiSkinCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<InkStone.SceneModules.CraftPresentation.HandmakeUiSkinCatalog>(path);
            if (catalog == null) return;
            var serialized = new SerializedObject(catalog);
            Set(serialized, "primaryButton", CraftArt + "button_flag_action.png");
            Set(serialized, "secondaryButton", CraftArt + "button_return.png");
            Set(serialized, "parchmentPanel", SelectionArt + "main_stone_selection_panel.png");
            Set(serialized, "headerPlaque", SelectionArt + "main_stone_selection_panel.png");
            Set(serialized, "progressTrack", CraftArt + "progress_arrow_horizontal.png");
            Set(serialized, "mapLocationCard", "Assets/SceneModules/Map/Art/map_notes_panel_v04.png");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void RestoreStaminaFill(Scene scene, string statusName)
        {
            var status = Find<Image>(scene, statusName);
            if (status == null) return;
            var fill = status.transform.Find("Fill")?.GetComponent<Image>();
            if (fill == null)
            {
                var owner = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                owner.transform.SetParent(status.transform, false);
                fill = owner.GetComponent<Image>();
            }
            fill.sprite = BuiltinSprite();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.color = new Color(.72f, .16f, .12f, .92f);
            fill.raycastTarget = false;
            var rect = fill.rectTransform;
            rect.anchorMin = new Vector2(.35f, .10f);
            rect.anchorMax = new Vector2(.91f, .30f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var view = status.GetComponent<StaminaStatusView>();
            if (view == null) return;
            var serialized = new SerializedObject(view);
            serialized.FindProperty("fillImage").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RestoreSlider(Scene scene, string sliderName)
        {
            var slider = Find<Slider>(scene, sliderName);
            if (slider == null) return;
            var background = slider.transform.Find("Background")?.GetComponent<Image>();
            if (background != null)
            {
                background.sprite = BuiltinSprite();
                background.type = Image.Type.Simple;
                background.color = new Color(.18f, .14f, .12f, .88f);
            }
            var fill = slider.fillRect?.GetComponent<Image>();
            if (fill != null)
            {
                fill.sprite = BuiltinSprite();
                fill.type = Image.Type.Simple;
                fill.color = new Color(.61f, .18f, .13f, .95f);
            }
            var handle = slider.handleRect?.GetComponent<Image>();
            if (handle != null)
            {
                handle.sprite = BuiltinSprite();
                handle.type = Image.Type.Simple;
                handle.color = new Color(.96f, .90f, .77f, 1f);
            }
        }

        private static void RestoreToggle(Scene scene, string name)
        {
            var toggle = Find<Toggle>(scene, name);
            if (toggle == null) return;
            var image = toggle.targetGraphic as Image;
            if (image != null)
            {
                image.sprite = Load("Assets/SceneModules/Settings/Art/UIv04/music_value_bar.png");
                image.type = Image.Type.Sliced;
                image.preserveAspect = false;
                image.color = Color.white;
            }
            var selected = toggle.graphic as Image;
            if (selected != null)
            {
                selected.sprite = BuiltinSprite();
                selected.type = Image.Type.Simple;
                selected.color = new Color(.55f, .12f, .09f, .26f);
            }
        }

        private static void RestoreProgressFill(Scene scene, string ownerName, string path)
        {
            var owner = Find<Image>(scene, ownerName);
            if (owner == null) return;
            Apply((owner.transform.Find("Fill") ?? owner.transform.Find("ProgressFill"))?.GetComponent<Image>(), path, false, false);
        }

        private static void ApplySpriteRenderer(Scene scene, string name, string path)
        {
            var renderer = Find<SpriteRenderer>(scene, name);
            if (renderer == null) return;
            renderer.sprite = Load(path);
            renderer.color = Color.white;
            EditorUtility.SetDirty(renderer);
        }

        private static void Apply(Scene scene, string name, string path, bool preserveAspect, bool sliced)
        {
            foreach (var image in All<Image>(scene).Where(image => image.name == name))
                Apply(image, path, preserveAspect, sliced);
        }

        private static void Apply(Image image, string path, bool preserveAspect, bool sliced)
        {
            if (image == null) return;
            image.sprite = Load(path);
            image.color = Color.white;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = image.GetComponent<Button>() != null || image.GetComponent<Toggle>() != null || image.raycastTarget;
            EditorUtility.SetDirty(image);
        }

        private static void RestorePrefab(string path, Action<GameObject> restore)
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                restore(prefab);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        private static void RemoveChildren(Scene scene, string parentName, string childName)
        {
            foreach (var parent in All<Transform>(scene).Where(item => item.name == parentName))
            {
                var child = parent.Find(childName);
                if (child != null) Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void Set(SerializedObject serialized, string property, string path)
        {
            serialized.FindProperty(property).objectReferenceValue = Load(path);
        }

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path)
            ?? throw new InvalidOperationException("Missing authored UI sprite: " + path);

        private static Sprite BuiltinSprite() =>
            AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        private static T Find<T>(Scene scene, string name) where T : Component =>
            All<T>(scene).FirstOrDefault(item => item.name == name);

        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }
}
#endif
