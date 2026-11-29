#if UNITY_EDITOR
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Quarry.Editor
{
    /// <summary>Idempotently adds the authored Quarry stamina HUD without changing existing transforms.</summary>
    public static class QuarryStaminaHudRepair
    {
        private const string ScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";
        private const string SpritePath = "Assets/SceneModules/Home/Art/buttons/btn_stamina.png";
        private const string ArtCatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";

        [MenuItem("InkStone/Repair Quarry Stamina HUD")]
        public static void Repair()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = Object.FindFirstObjectByType<QuarrySceneRoot>();
            if (root == null) throw new System.InvalidOperationException("Quarry 场景缺少 QuarrySceneRoot。");
            var canvas = GameObject.Find("QuarryHudCanvas");
            if (canvas == null) canvas = CreateCanvas();
            var safe = canvas.transform.Find("SafeArea");
            if (safe == null)
            {
                var safeObject = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect));
                safeObject.transform.SetParent(canvas.transform, false);
                var safeRect = safeObject.GetComponent<RectTransform>(); safeRect.anchorMin = Vector2.zero; safeRect.anchorMax = Vector2.one; safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;
                safe = safeObject.transform;
            }
            var status = safe.Find("StaminaStatus")?.GetComponent<StaminaStatusView>();
            if (status == null) status = CreateStatus(safe);
            var so = new SerializedObject(root);
            so.FindProperty("staminaStatusView").objectReferenceValue = status;
            so.FindProperty("staminaButton").objectReferenceValue = status == null
                ? null
                : status.GetComponent<Button>() ?? status.gameObject.AddComponent<Button>();
            if (so.FindProperty("artCatalog").objectReferenceValue == null)
                so.FindProperty("artCatalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(ArtCatalogPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        public static void RepairFromCommandLine() => Repair();

        private static GameObject CreateCanvas()
        {
            var canvas = new GameObject("QuarryHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 50;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = 1;
            return canvas;
        }

        private static StaminaStatusView CreateStatus(Transform parent)
        {
            var owner = new GameObject("StaminaStatus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(StaminaStatusView));
            owner.transform.SetParent(parent, false);
            var rect = owner.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(42, -42); rect.sizeDelta = new Vector2(300, 88);
            var sprite = AssetDatabase.LoadAllAssetsAtPath(SpritePath).OfType<Sprite>().FirstOrDefault();
            var background = owner.GetComponent<Image>(); background.sprite = sprite; background.preserveAspect = true; background.color = Color.white;
            var fillOwner = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); fillOwner.transform.SetParent(owner.transform, false);
            var fill = fillOwner.GetComponent<Image>(); fill.color = new Color(.75f, .22f, .13f, .9f); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            var fillRect = fill.rectTransform; fillRect.anchorMin = new Vector2(.49f,.28f); fillRect.anchorMax = new Vector2(.83f,.72f); fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var textOwner = new GameObject("StaminaValue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)); textOwner.transform.SetParent(owner.transform, false);
            var text = textOwner.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 25; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleRight; text.color = new Color(.12f,.12f,.12f); text.raycastTarget = false;
            var textRect = text.rectTransform; textRect.anchorMin = new Vector2(.5f,.1f); textRect.anchorMax = new Vector2(.93f,.9f); textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            var serialized = new SerializedObject(owner.GetComponent<StaminaStatusView>());
            serialized.FindProperty("valueText").objectReferenceValue = text;
            serialized.FindProperty("fillImage").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return owner.GetComponent<StaminaStatusView>();
        }
    }
}
#endif
