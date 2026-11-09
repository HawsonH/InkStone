using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    /// <summary>
    /// Geometry shared by the authored mobile pages. This intentionally changes only
    /// RectTransforms and never supplies sprites, colors, or business behaviour.
    /// </summary>
    public static class MobilePageLayoutRules
    {
        public const float PrimaryWidth = 576f;
        public const float PrimaryHeight = 192f;
        public const float DualActionWidth = 480f;
        public const float BackWidth = 240f;
        public const float TouchHeight = 192f;

        public static void Apply(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;

            switch (scene.name)
            {
                case "Home": ApplyHome(scene); break;
                case "Settings": ApplySettings(scene); break;
                case "Warehouse": ApplyWarehouse(scene); break;
                case "Order": ApplyOrder(scene); break;
                case "MaterialSelection": ApplySelection(scene); break;
                case "Design": ApplyDesign(scene); break;
                case "Map": ApplyMap(scene); break;
                case "Quarry": ApplyQuarry(scene); break;
                case "Carving": ApplyCarving(scene); break;
                case "Polishing":
                case "Waxing": ApplyScratch(scene); break;
                case "Settlement": ApplySettlement(scene); break;
                case "Shop": ApplyShop(scene); break;
            }
        }

        private static void ApplyHome(Scene scene)
        {
            Touch(scene, "SettingsButton", TouchHeight, TouchHeight);
            Touch(scene, "OrderButton", TouchHeight, TouchHeight);
        }

        private static void ApplySettings(Scene scene)
        {
            Back(scene, "BackButton");
            Bottom(scene, "SaveButton");
            Slider(scene, "MusicVolumeSlider");
            Slider(scene, "SoundEffectsVolumeSlider");
            Touch(scene, "ChineseLanguageToggle", 432f, TouchHeight);
            Touch(scene, "EnglishLanguageToggle", 432f, TouchHeight);
            ConfigureHapticsRow(scene);
        }

        private static void ApplyWarehouse(Scene scene)
        {
            Back(scene, "ReturnButton");
            Bottom(scene, "OpenButton");
            Touch(scene, "CloseButton", TouchHeight, TouchHeight);
            Touch(scene, "SaleButton", PrimaryWidth, PrimaryHeight);
            MinimumHeight(scene, "Category_Stone", 168f);
            MinimumHeight(scene, "Category_InProgressInkstone", 168f);
            MinimumHeight(scene, "Category_FinishedInkstone", 168f);
            Touch(scene, "InventoryScrollbar", 144f, Mathf.Max(720f, RectHeight(scene, "InventoryScrollbar")));
            Modal(scene, "DetailPanel", "CloseButton", new Vector2(888f, 1380f));
        }

        private static void ApplyOrder(Scene scene)
        {
            Back(scene, "ReturnButton");
            Touch(scene, "RecordsButton", TouchHeight, TouchHeight);
            Touch(scene, "CloseButton", TouchHeight, TouchHeight);
            Modal(scene, "RecordsPanel", "CloseButton", new Vector2(888f, 1320f));
            var viewport = Find<RectTransform>(scene, "OrdersViewport");
            if (viewport != null) viewport.anchoredPosition = new Vector2(0f, -36f);
        }

        private static void ApplySelection(Scene scene)
        {
            Back(scene, "BackButton");
            BottomPair(scene, "ContinueButton", "ConfirmButton");
        }

        private static void ApplyDesign(Scene scene)
        {
            Back(scene, "ReturnButton");
            Bottom(scene, "ConfirmButton");
        }

        private static void ApplyMap(Scene scene)
        {
            Back(scene, "ReturnButton");
            Bottom(scene, "OpenMinesButton");
            Touch(scene, "CloseButton", TouchHeight, TouchHeight);
            Modal(scene, "MapDescriptionPanel", "CloseButton", new Vector2(888f, 576f));
            foreach (var button in All<Button>(scene))
            {
                var belongsToMarker = button.GetComponentsInParent<MonoBehaviour>(true)
                    .Any(component => component != null && component.GetType().Name == "MapLocationMarkerView");
                if (belongsToMarker) Touch((RectTransform)button.transform, TouchHeight, TouchHeight, false);
            }
        }

        private static void ApplyQuarry(Scene scene)
        {
            Back(scene, "ReturnButton");
            Bottom(scene, "OpenMaterialSelectionButton");
            Touch(scene, "StaminaStatus", 480f, TouchHeight);
        }

        private static void ApplyCarving(Scene scene)
        {
            Back(scene, "ReturnButton");
            Bottom(scene, "ActionButton");
        }

        private static void ApplyScratch(Scene scene)
        {
            Back(scene, "ReturnButton");
            Touch(scene, "SettlementButton", PrimaryWidth, PrimaryHeight);
            Touch(scene, "FeedbackCloseButton", TouchHeight, TouchHeight);
        }

        private static void ApplySettlement(Scene scene)
        {
            BottomPair(scene, "ReturnButton", "WarehouseButton");
        }

        private static void ApplyShop(Scene scene)
        {
            Back(scene, "Return");
            Bottom(scene, "Sell");
            var tabs = Find<RectTransform>(scene, "CategoryTabs");
            if (tabs != null)
            {
                var group = tabs.GetComponent<HorizontalLayoutGroup>();
                if (group != null) group.enabled = false;
            }
            var inkstone = Find<RectTransform>(scene, "InkstoneTab");
            if (inkstone != null)
                Place(inkstone, new Vector2(.5f, .5f), Vector2.zero, new Vector2(PrimaryWidth, PrimaryHeight));
            SetActive(scene, "RawStoneTab", false);
            SetActive(scene, "ToolsTab", false);
            Touch(scene, "Confirm", PrimaryWidth, PrimaryHeight);
            Touch(scene, "Close", TouchHeight, TouchHeight);
            Modal(scene, "ConfirmPanel", "Close", new Vector2(888f, 720f));
        }

        private static void Back(Scene scene, string name)
        {
            var rect = Find<RectTransform>(scene, name);
            if (rect == null) return;
            Place(rect, new Vector2(0f, 1f), new Vector2(168f, -132f), new Vector2(BackWidth, TouchHeight));
        }

        private static void Bottom(Scene scene, string name)
        {
            var rect = Find<RectTransform>(scene, name);
            if (rect == null) return;
            Place(rect, new Vector2(.5f, 0f), new Vector2(0f, 144f), new Vector2(PrimaryWidth, PrimaryHeight));
        }

        private static void BottomPair(Scene scene, string secondary, string primary)
        {
            var left = Find<RectTransform>(scene, secondary);
            var right = Find<RectTransform>(scene, primary);
            if (left != null)
                Place(left, new Vector2(.5f, 0f), new Vector2(-252f, 144f), new Vector2(DualActionWidth, PrimaryHeight));
            if (right != null)
                Place(right, new Vector2(.5f, 0f), new Vector2(252f, 144f), new Vector2(DualActionWidth, PrimaryHeight));
        }

        private static void Slider(Scene scene, string name)
        {
            var slider = Find<Slider>(scene, name);
            if (slider == null) return;
            Touch((RectTransform)slider.transform, PrimaryWidth, TouchHeight, false);
            if (slider.handleRect != null)
            {
                var area = slider.handleRect.parent as RectTransform;
                if (area != null) area.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 120f);
                slider.handleRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 64f);
            }
        }

        private static void ConfigureHapticsRow(Scene scene)
        {
            var row = Find<RectTransform>(scene, "HapticsRow");
            var toggle = Find<Toggle>(scene, "HapticsToggle");
            if (row == null || toggle == null) return;
            Touch(row, 888f, TouchHeight, false);
            var image = row.GetComponent<Image>() ?? row.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, .001f);
            image.raycastTarget = true;
            if (toggle.targetGraphic is Image targetGraphic) targetGraphic.raycastTarget = false;
            var hitTarget = row.GetComponent<ToggleRowHitTarget>() ?? row.gameObject.AddComponent<ToggleRowHitTarget>();
            hitTarget.Configure(toggle);
        }

        private static void Modal(Scene scene, string panelName, string closeName, Vector2 size)
        {
            var panel = Find<RectTransform>(scene, panelName);
            if (panel != null)
                Place(panel, new Vector2(.5f, .5f), Vector2.zero, size);
            var close = Find<RectTransform>(scene, closeName);
            if (close != null && panel != null && close.IsChildOf(panel))
                Place(close, new Vector2(1f, 1f), new Vector2(-120f, -120f), new Vector2(TouchHeight, TouchHeight));
        }

        private static void MinimumHeight(Scene scene, string name, float height)
        {
            var rect = Find<RectTransform>(scene, name);
            if (rect == null) return;
            var element = rect.GetComponent<LayoutElement>();
            if (element == null) element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = Mathf.Max(element.minHeight, height);
            element.preferredHeight = Mathf.Max(element.preferredHeight, height);
        }

        private static void Touch(Scene scene, string name, float width, float height)
        {
            var rect = Find<RectTransform>(scene, name);
            if (rect != null) Touch(rect, width, height, false);
        }

        private static void Touch(RectTransform rect, float width, float height, bool resetAnchor)
        {
            if (resetAnchor)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.pivot = new Vector2(.5f, .5f);
            }
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private static float RectHeight(Scene scene, string name)
        {
            var rect = Find<RectTransform>(scene, name);
            return rect == null ? 0f : rect.rect.height;
        }

        private static void SetActive(Scene scene, string name, bool value)
        {
            var transform = Find<Transform>(scene, name);
            if (transform != null && transform.gameObject.activeSelf != value)
                transform.gameObject.SetActive(value);
        }

        private static T Find<T>(Scene scene, string name) where T : Component =>
            All<T>(scene).FirstOrDefault(component => component.name == name);

        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }
}
