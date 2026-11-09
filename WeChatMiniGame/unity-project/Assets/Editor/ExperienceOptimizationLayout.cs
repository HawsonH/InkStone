#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.SceneModules.Design;
using InkStone.SceneModules.MaterialSelection;
using InkStone.SceneModules.Order;
using InkStone.SceneModules.Shop;
using InkStone.SceneModules.Warehouse;
using InkStone.Shared;
using InkStone.Shared.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Editor
{
    public static partial class ExperienceOptimization
    {
        private const string WarehouseArt = "Assets/SceneModules/Warehouse/Art/UIv04/";

        [MenuItem("InkStone/UI/Apply Playtest Optimization (One Time)")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EditPrefab("Assets/SceneModules/Order/Prefabs/OrderCard.prefab", RepairOrderCard);
                EditPrefab("Assets/SceneModules/MaterialSelection/Prefabs/EllipticalStoneCarouselItem.prefab", RepairStoneView);
                EditPrefab("Assets/SceneModules/Shop/Prefabs/ShopProduct.prefab", RepairShopProduct);
                EditPrefab("Assets/GameSystems/GameFlow/Unity/Resources/SettingsOverlayButton.prefab", RepairSettingsButton);
                EditPrefab("Assets/Shared/UI/Resources/UI/StaminaPurchaseConfirmation.prefab", RepairPurchase);
                foreach (var page in Pages)
                {
                    var scene = EditorSceneManager.OpenScene(PathFor(page));
                    RepairScene(scene, page);
                    foreach (var component in All<Transform>(scene).SelectMany(t => t.GetComponents<Component>()))
                        if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally { EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity"); }
            Debug.Log("Playtest UI optimization saved; existing sprites, GUIDs and process surfaces retained.");
        }

        // Also usable on temporary scene copies: no asset import or save occurs here.
        public static void RepairScene(Scene scene, string page)
        {
            if (page != "Home" && page != "Settings" && !All<Button>(scene).Any(b => b.name == "SettingsButton" || b.name == "SettingsOverlayButton"))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameSystems/GameFlow/Unity/Resources/SettingsOverlayButton.prefab");
                var owner = (GameObject)PrefabUtility.InstantiatePrefab(prefab, All<ResponsivePageLayout>(scene).Single().Content);
                owner.name = "SettingsOverlayButton";
            }
            foreach (var button in All<Button>(scene))
            {
                switch (button.name)
                {
                    case "BackButton": case "ReturnButton": case "Return":
                        Place((RectTransform)button.transform, new(0, 1), new(168, -132), new(240, 192));
                        LocalizedText.Set(button.transform.Find("Label")?.GetComponent<Text>(), "返回");
                        InsetLabel(button); break;
                    case "OpenButton": case "SaveButton": case "ActionButton": case "WarehouseButton" when page == "Settlement":
                    case "Sell": case "SettlementButton": case "OpenMinesButton": case "OpenMaterialSelectionButton":
                        Place((RectTransform)button.transform, new(.5f, 0), new(0, 144), new(576, 192));
                        InsetLabel(button); break;
                    case "CloseButton": case "FeedbackCloseButton": case "Close":
                        ((RectTransform)button.transform).sizeDelta = new(312, 192);
                        InsetLabel(button); break;
                    case "SettingsOverlayButton": RepairSettingsButton(button.gameObject); break;
                }
            }
            switch (page)
            {
                case "Home": RepairHome(scene); break;
                case "Settings": RepairSettings(scene); break;
                case "Warehouse": RepairWarehouse(scene); break;
                case "Order": RepairOrder(scene); break;
                case "MaterialSelection": RepairSelection(scene); break;
                case "Design": RepairDesign(scene); break;
                case "Map":
                    var description = Find<Text>(scene, "MapDescriptionText");
                    description.rectTransform.sizeDelta = new(792, 168);
                    var heading = Find<Text>(scene, "InfoHeading");
                    heading.rectTransform.sizeDelta = new(792, 72);
                    break;
                case "Settlement":
                    Place(Find<RectTransform>(scene, "DetailText"), new(.5f, .5f), new(0, -414), new(792, 216));
                    break;
                case "Shop": RepairShop(scene); break;
            }
            foreach (var purchase in All<StaminaPurchaseConfirmationView>(scene)) RepairPurchase(purchase.gameObject);
            foreach (var text in All<Text>(scene)) { text.raycastTarget = false; text.resizeTextForBestFit = false; }
            foreach (var layout in All<ResponsivePageLayout>(scene)) layout.Refresh();
            Canvas.ForceUpdateCanvases();
        }

        private static void RepairHome(Scene scene)
        {
            var statusRow = Find<RectTransform>(scene, "TopStatusRow");
            Place(statusRow, new(.5f, 1), new(0, -144), new(984, 192));
            var column = Find<RectTransform>(scene, "TopActionColumn");
            Place(column, new(1, 1), new(-264, -444), new(432, 432));
            var group = column.GetComponent<VerticalLayoutGroup>();
            group.spacing = 24; group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            foreach (var name in new[] { "SettingsButton", "OrderButton" })
            {
                var button = Find<Button>(scene, name);
                ((RectTransform)button.transform).sizeDelta = new(432, 192);
                var element = Ensure<LayoutElement>(button.gameObject);
                element.minWidth = element.preferredWidth = 432;
                element.minHeight = element.preferredHeight = 192;
                InsetLabel(button);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(column);
            foreach (var name in new[] { "MoneyStatus", "StaminaStatus" })
            {
                var status = Find<Transform>(scene, name);
                ((RectTransform)status).sizeDelta = new(480, 192);
                var statusSize = Ensure<LayoutElement>(status.gameObject);
                statusSize.minHeight = statusSize.preferredHeight = 192;
                status.GetComponent<Image>().type = Image.Type.Simple;
                status.GetComponent<Image>().preserveAspect = true;
                var label = status.Find("Label").GetComponent<Text>();
                Stretch(label.rectTransform, new(.36f, .44f), new(.90f, .82f));
                label.alignment = TextAnchor.MiddleLeft;
                var value = status.Find(name == "MoneyStatus" ? "MoneyValue" : "StaminaValue").GetComponent<Text>();
                Stretch(value.rectTransform, new(.36f, .18f), new(.90f, .56f));
                value.alignment = TextAnchor.MiddleLeft;
                // Remove only the duplicate emblem left by the revoked generic skin.
                var duplicate = status.Find("StatusIcon");
                if (duplicate != null) Object.DestroyImmediate(duplicate.gameObject);
            }
        }

        private static void RepairSettings(Scene scene)
        {
            Place(Find<RectTransform>(scene, "PageTitle"), new(.5f, 1), new(144, -156), new(552, 96));
            Place(Find<RectTransform>(scene, "AudioGroup"), new(.5f, 1), new(0, -456), new(888, 504));
            foreach (var prefix in new[] { "Music", "SoundEffects" })
            {
                Place(Find<RectTransform>(scene, prefix + "Icon"), new(0, .5f), new(72, 0), new(96, 96));
                Place(Find<RectTransform>(scene, prefix + "Label"), new(.5f, 1), new(0, -30), new(540, 72));
                Place(Find<RectTransform>(scene, prefix + "SliderFrame"), new(.5f, 0), new(0, 72), new(552, 144));
                Place(Find<RectTransform>(scene, prefix + "VolumeValue"), new(1, .5f), new(-70, -30), new(132, 96));
                var slider = Find<Slider>(scene, prefix + "VolumeSlider");
                Place((RectTransform)slider.transform, new(.5f, .5f), Vector2.zero, new(456, 192));
            }
            Place(Find<RectTransform>(scene, "LanguageGroup"), new(.5f, .5f), new(0, -200), new(840, 288));
            Place(Find<RectTransform>(scene, "ChineseLanguageToggle"), new(.5f, .5f), new(-210, 0), new(396, 168));
            Place(Find<RectTransform>(scene, "EnglishLanguageToggle"), new(.5f, .5f), new(210, 0), new(396, 168));
            Place(Find<RectTransform>(scene, "HapticsRow"), new(.5f, 0), new(0, 216), new(792, 192));
            var row = Find<RectTransform>(scene, "HapticsRow");
            var hit = Ensure<Image>(row.gameObject); hit.color = new Color(1, 1, 1, .001f); hit.raycastTarget = true;
            Ensure<ToggleRowHitTarget>(row.gameObject).Configure(Find<Toggle>(scene, "HapticsToggle"));
        }

        private static void RepairWarehouse(Scene scene)
        {
            Place(Find<RectTransform>(scene, "WarehousePanel"), new(.5f, .5f), new(0, 0), new(984, 1392));
            var title = Find<Transform>(scene, "WarehousePanel").Find("Title") as RectTransform;
            Place(title, new(.5f, 1), new(0, -138), new(792, 96));
            Place(Find<RectTransform>(scene, "CategoryTabs"), new(.5f, 1), new(0, -288), new(888, 192));
            var root = All<WarehouseSceneRoot>(scene).Single();
            var counts = new Text[3];
            var names = new[] { "Category_Stone", "Category_InProgressInkstone", "Category_FinishedInkstone" };
            for (var i = 0; i < names.Length; i++)
            {
                var button = Find<Button>(scene, names[i]);
                Place((RectTransform)button.transform, new(.5f, .5f), new((i - 1) * 296, 0), new(280, 192));
                var background = button.GetComponent<Image>();
                var icon = ImageChild(button.transform, "CategoryIcon");
                if (icon.sprite == null) icon.sprite = background.sprite;
                icon.preserveAspect = true; icon.raycastTarget = false;
                background.sprite = null; background.color = new Color(1, 1, 1, .001f);
                button.targetGraphic = icon;
                Place(icon.rectTransform, new(.5f, .5f), new(-82, 0), new(104, 96));
                var label = button.transform.Find("Label").GetComponent<Text>();
                Place(label.rectTransform, new(.5f, .5f), new(56, 36), new(168, 96));
                counts[i] = TextChild(button.transform, "Count", label);
                Place(counts[i].rectTransform, new(.5f, .5f), new(56, -60), new(168, 72));
            }
            ArrayReference(root, "categoryCounts", counts);
            var viewport = Find<RectTransform>(scene, "InventoryViewport");
            Place(viewport, new(.5f, .5f), new(0, -144), new(768, 864));
            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            var bar = Find<Scrollbar>(scene, "InventoryScrollbar");
            Place((RectTransform)bar.transform, new(1, .5f), new(-36, -144), new(144, 864));
            var barImage = bar.GetComponent<Image>();
            var track = ImageChild(bar.transform, "Track");
            if (track.sprite == null) track.sprite = barImage.sprite;
            track.type = Image.Type.Sliced; track.raycastTarget = false; track.transform.SetAsFirstSibling();
            track.rectTransform.anchorMin = new(.5f, 0); track.rectTransform.anchorMax = new(.5f, 1);
            track.rectTransform.sizeDelta = new(24, 0); track.rectTransform.anchoredPosition = Vector2.zero;
            barImage.sprite = null; barImage.color = new Color(1, 1, 1, .001f);
            var handleArea = (RectTransform)bar.handleRect.parent;
            handleArea.anchorMin = new(.5f, 0); handleArea.anchorMax = new(.5f, 1);
            handleArea.sizeDelta = new(24, -16); handleArea.anchoredPosition = Vector2.zero;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            Place(Find<RectTransform>(scene, "DetailPanel"), new(.5f, .5f), Vector2.zero, new(936, 1392));
            foreach (var entry in new[] { ("NameText", 180f, 96f), ("MaterialText", 660f, 84f), ("DesignText", 756f, 84f), ("ScoreText", 870f, 132f), ("ResultText", 1014f, 132f) })
                Place(Find<RectTransform>(scene, entry.Item1), new(.5f, 1), new(0, -entry.Item2), new(744, entry.Item3));
            Place(Find<RectTransform>(scene, "ItemImage"), new(.5f, 1), new(0, -420), new(648, 360));
            Place(Find<RectTransform>(scene, "FeedbackText"), new(.5f, 0), new(0, 312), new(888, 84));
            var sale = Find<Button>(scene, "SaleButton");
            Place((RectTransform)sale.transform, new(.5f, 0), new(0, 144), new(576, 192)); InsetLabel(sale);
        }

        private static void RepairOrder(Scene scene)
        {
            var viewport = Find<RectTransform>(scene, "OrdersViewport");
            viewport.anchorMin = new(.5f, 0); viewport.anchorMax = new(.5f, 1); viewport.pivot = new(.5f, .5f);
            viewport.sizeDelta = new(984, -624); viewport.anchoredPosition = new(0, -12);
            var layout = viewport.GetComponent<ScrollRect>().content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 24; layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            foreach (var card in All<OrderCardView>(scene)) RepairOrderCard(card.gameObject);
            var records = Find<Button>(scene, "RecordsButton");
            Place((RectTransform)records.transform, new(.5f, 0), new(0, 144), new(576, 192)); InsetLabel(records);
            var panel = Find<Image>(scene, "RecordsPanel");
            panel.sprite = Sprite(WarehouseArt + "warehouse_v04_panel.png"); panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new(.5f, .5f), Vector2.zero, new(936, 1392));
            Place(panel.transform.Find("Title") as RectTransform, new(.5f, 1), new(-72, -144), new(552, 144));
            var close = panel.transform.Find("CloseButton").GetComponent<Button>();
            Place((RectTransform)close.transform, new(1, 1), new(-168, -144), new(288, 192)); InsetLabel(close);
            var frame = RectChild(panel.transform, "RecordsViewport");
            Stretch(frame, new(0, 0), new(1, 1)); frame.offsetMin = new(72, 84); frame.offsetMax = new(-72, -264);
            Ensure<RectMask2D>(frame.gameObject);
            var hit = Ensure<Image>(frame.gameObject); hit.color = new Color(1, 1, 1, .001f); hit.raycastTarget = true;
            var content = RectChild(frame, "RecordsContent");
            content.anchorMin = new(0, 1); content.anchorMax = Vector2.one; content.pivot = new(.5f, 1);
            content.sizeDelta = Vector2.zero; content.anchoredPosition = Vector2.zero;
            var group = Ensure<VerticalLayoutGroup>(content.gameObject);
            group.spacing = 24; group.childControlWidth = group.childControlHeight = true;
            group.padding = new RectOffset(24, 24, 12, 24);
            group.childForceExpandWidth = true; group.childForceExpandHeight = false;
            Ensure<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rows = panel.GetComponentsInChildren<Text>(true).Where(t => t.name.StartsWith("Record_")).OrderBy(t => t.name).ToArray();
            foreach (var row in rows)
            {
                row.transform.SetParent(content, false); row.alignment = TextAnchor.UpperLeft;
                row.rectTransform.sizeDelta = new(792, 240);
                var element = Ensure<LayoutElement>(row.gameObject); element.minHeight = 216; element.preferredHeight = -1;
            }
            var scroll = Ensure<ScrollRect>(frame.gameObject);
            scroll.viewport = frame; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var empty = TextChild(frame, "RecordsEmptyText", rows[0]); LocalizedText.Set(empty, "暂无记录");
            Stretch(empty.rectTransform, Vector2.zero, Vector2.one); empty.alignment = TextAnchor.MiddleCenter;
            var root = All<OrderPageSceneRoot>(scene).Single();
            Reference(root, "recordsScrollRect", scroll); Reference(root, "recordsEmptyText", empty);
        }

        private static void RepairOrderCard(GameObject owner)
        {
            var element = Ensure<LayoutElement>(owner); element.minHeight = element.preferredHeight = 360;
            ((RectTransform)owner.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 360);
            var submit = owner.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "SubmitButton");
            if (submit != null) { ((RectTransform)submit.transform).sizeDelta = new(360, 168); InsetLabel(submit); }
        }

        private static void RepairSelection(Scene scene)
        {
            var emptyShell = All<Transform>(scene).FirstOrDefault(t => t.name == "StoneSelectionUI" && t.childCount == 0);
            if (emptyShell != null) Object.DestroyImmediate(emptyShell.gameObject);
            foreach (var view in All<EllipticalStoneCarouselItemView>(scene)) RepairStoneView(view.gameObject);
            foreach (var entry in new[] { ("ContinueButton", -252f), ("ConfirmButton", 252f) })
            {
                var button = Find<Button>(scene, entry.Item1);
                Place((RectTransform)button.transform, new(.5f, 0), new(entry.Item2, 144), new(480, 192)); InsetLabel(button);
            }
            var description = Find<RectTransform>(scene, "SelectedDescriptionViewport");
            Place(description, new(.5f, 1), new(0, -348), new(792, 168));
            Place(Find<RectTransform>(scene, "StoneIntroductionPanel"), new(.5f, 0), new(0, 624), new(984, 480));
            Place(Find<RectTransform>(scene, "Feedback"), new(.5f, 0), new(0, 312), new(888, 84));
        }

        private static void RepairStoneView(GameObject owner)
        {
            var view = owner.GetComponent<EllipticalStoneCarouselItemView>();
            if (view != null) Vector(view, "visibleContentSize", new(420, 500));
        }

        private static void RepairDesign(Scene scene)
        {
            var stack = All<DesignCardStack>(scene).Single();
            Number(stack, "orbitHorizontalRadius", 3f); Number(stack, "orbitVerticalRadius", 1.2f);
            Number(stack, "orbitRearScale", .58f);
            Place(Find<RectTransform>(scene, "InstructionPanel"), new(.5f, 0), new(0, 600), new(984, 432));
            Place(Find<RectTransform>(scene, "DesignFeedbackText"), new(.5f, 0), new(0, 312), new(888, 84));
            var button = Find<Button>(scene, "ConfirmButton");
            Place((RectTransform)button.transform, new(.5f, 0), new(0, 144), new(576, 192)); InsetLabel(button);
        }

        private static void RepairShop(Scene scene)
        {
            var background = Find<Image>(scene, "Background"); background.sprite = Sprite(WarehouseArt + "warehouse_v04_background.png");
            var parent = All<ResponsivePageLayout>(scene).Single().Content;
            var panel = ImageChild(parent, "ShopPanel"); panel.sprite = Sprite(WarehouseArt + "warehouse_v04_panel.png");
            panel.type = Image.Type.Sliced; panel.raycastTarget = false;
            Place(panel.rectTransform, new(.5f, .5f), Vector2.zero, new(984, 1392)); panel.transform.SetAsFirstSibling();
            foreach (var product in All<ShopProductView>(scene)) RepairShopProduct(product.gameObject);
            var confirm = Find<Image>(scene, "ConfirmPanel"); confirm.sprite = panel.sprite; confirm.type = Image.Type.Sliced;
            var tab = Find<Button>(scene, "InkstoneTab");
            var tabImage = tab.GetComponent<Image>();
            tabImage.sprite = null; tabImage.color = new Color(1, 1, 1, .001f);
            var tabIcon = ImageChild(tab.transform, "CategoryIcon");
            tabIcon.sprite = Sprite(WarehouseArt + "tab_grid.png");
            tabIcon.preserveAspect = true; tabIcon.raycastTarget = false;
            Place(tabIcon.rectTransform, new(0, .5f), new(96, 0), new(96, 96));
            tab.targetGraphic = tabIcon;
            Stretch(tab.transform.Find("Label").GetComponent<Text>().rectTransform, new(.22f, .15f), new(.90f, .85f));
            var root = All<ShopPageSceneRoot>(scene).Single();
            Reference(root, "backgroundSprite", background.sprite); Reference(root, "panelSprite", panel.sprite);
            Reference(root, "cardSprite", Sprite(WarehouseArt + "warehouse_v04_slot.png"));
        }

        private static void RepairShopProduct(GameObject owner)
        {
            owner.GetComponent<Image>().sprite = Sprite(WarehouseArt + "warehouse_v04_slot.png");
            var selection = owner.transform.Find("Selection")?.GetComponent<Image>();
            if (selection != null) selection.sprite = owner.GetComponent<Image>().sprite;
        }

        private static void RepairSettingsButton(GameObject owner)
        {
            var button = owner.GetComponent<Button>(); if (button == null) return;
            var rect = (RectTransform)owner.transform;
            Place(rect, new(1, 1), new(-240, -132), new(384, 192));
            var root = owner.GetComponent<Image>();
            var icon = ImageChild(owner.transform, "SettingsIcon");
            if (icon.sprite == null) icon.sprite = root.sprite;
            icon.preserveAspect = true; icon.raycastTarget = false;
            Place(icon.rectTransform, new(1, .5f), new(-84, 0), new(144, 144));
            root.sprite = null; root.color = new Color(1, 1, 1, .001f);
            var label = owner.transform.Find("Label")?.GetComponent<Text>();
            if (label != null) { Stretch(label.rectTransform, new(0, .15f), new(.55f, .85f)); label.raycastTarget = false; }
        }

        private static void RepairPurchase(GameObject owner)
        {
            var confirm = owner.transform.Find("Panel/ConfirmButton")?.GetComponent<Button>();
            var cancel = owner.transform.Find("Panel/CancelButton")?.GetComponent<Button>();
            if (confirm != null) InsetLabel(confirm);
            if (cancel != null)
            {
                Place((RectTransform)cancel.transform, new(1, 1), new(-204, -96), new(360, 192));
                InsetLabel(cancel);
            }
        }

        private static void InsetLabel(Button button)
        {
            var label = button.transform.Find("Label")?.GetComponent<Text>();
            var image = button.GetComponent<Image>();
            if (label == null || image == null || image.sprite == null) return;
            image.preserveAspect = true; image.raycastTarget = true;
            var rect = (RectTransform)button.transform;
            var aspect = image.sprite.rect.width / image.sprite.rect.height;
            var height = Mathf.Min(rect.rect.height, rect.rect.width / aspect);
            var fraction = height / Mathf.Max(1, rect.rect.height);
            var widthFraction = height * aspect / Mathf.Max(1, rect.rect.width);
            Stretch(label.rectTransform, new(.5f - widthFraction * .07f, .5f - fraction * .42f),
                new(.5f + widthFraction * .41f, .5f + fraction * .42f));
            label.raycastTarget = false; label.resizeTextForBestFit = false;
            label.alignment = TextAnchor.MiddleCenter; label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static void EditPrefab(string path, Action<GameObject> repair)
        {
            var owner = PrefabUtility.LoadPrefabContents(path);
            try { repair(owner); PrefabUtility.SaveAsPrefabAsset(owner, path); }
            finally { PrefabUtility.UnloadPrefabContents(owner); }
        }
        private static T Ensure<T>(GameObject owner) where T : Component => owner.GetComponent<T>() ?? owner.AddComponent<T>();
        private static T Find<T>(Scene scene, string name) where T : Component => All<T>(scene).First(c => c.name == name);
        private static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException(path);
        private static RectTransform RectChild(Transform parent, string name)
        {
            var existing = parent.Find(name) as RectTransform;
            if (existing != null) return existing;
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
        }
        private static Image ImageChild(Transform parent, string name) => Ensure<Image>(RectChild(parent, name).gameObject);
        private static Text TextChild(Transform parent, string name, Text template)
        {
            var text = Ensure<Text>(RectChild(parent, name).gameObject);
            text.font = template.font; text.fontSize = template.fontSize; text.color = template.color;
            text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ensure<UiTextStyle>(text.gameObject).Configure(UiTextRole.Caption);
            return text;
        }
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Reference(Object owner, string name, Object value)
        { var data = new SerializedObject(owner); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void ArrayReference(Object owner, string name, Object[] value)
        {
            var data = new SerializedObject(owner); var property = data.FindProperty(name); property.arraySize = value.Length;
            for (var i = 0; i < value.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = value[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Number(Object owner, string name, float value)
        { var data = new SerializedObject(owner); data.FindProperty(name).floatValue = value; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Vector(Object owner, string name, Vector2 value)
        { var data = new SerializedObject(owner); data.FindProperty(name).vector2Value = value; data.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
#endif
