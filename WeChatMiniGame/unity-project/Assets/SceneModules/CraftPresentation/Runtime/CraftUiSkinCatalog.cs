using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.CraftPresentation
{
    [CreateAssetMenu(menuName = "InkStone/Craft UI Skin Catalog", fileName = "HandmakeUiSkinCatalog")]
    public sealed class HandmakeUiSkinCatalog : ScriptableObject
    {
        const string ResourcePath = "HandmakeInkstone/UiSkinCatalog";
        [SerializeField] Sprite primaryButton;
        [SerializeField] Sprite secondaryButton;
        [SerializeField] Sprite parchmentPanel;
        [SerializeField] Sprite headerPlaque;
        [SerializeField] Sprite progressTrack;
        [SerializeField] Sprite mapLocationCard;
        public Sprite PrimaryButton => primaryButton;
        public Sprite SecondaryButton => secondaryButton;
        public Sprite ParchmentPanel => parchmentPanel;
        public Sprite HeaderPlaque => headerPlaque;
        public Sprite ProgressTrack => progressTrack;
        public Sprite MapLocationCard => mapLocationCard;
        public static HandmakeUiSkinCatalog Load() => Resources.Load<HandmakeUiSkinCatalog>(ResourcePath);
    }

    public static class HandmakeUiSkin
    {
        static HandmakeUiSkinCatalog Catalog => HandmakeUiSkinCatalog.Load();
        public static void ApplyHeader(Image image) => Apply(image, Catalog != null ? Catalog.HeaderPlaque : null, new Color(0.16f, 0.1f, 0.055f, 0.94f));
        public static void ApplyPanel(Image image) => Apply(image, Catalog != null ? Catalog.ParchmentPanel : null, new Color(0.98f, 0.94f, 0.84f, 0.96f));
        public static void ApplyButton(Image image, bool primary) => Apply(image, Catalog != null ? (primary ? Catalog.PrimaryButton : Catalog.SecondaryButton) : null, primary ? new Color(0.38f, 0.24f, 0.12f, 1f) : new Color(0.82f, 0.77f, 0.65f, 1f));
        public static void ApplyProgressTrack(Image image) => Apply(image, Catalog != null ? Catalog.ProgressTrack : null, new Color(0.22f, 0.16f, 0.10f, 0.85f));
        public static void ApplyMapLocation(Image image) => Apply(image, Catalog != null ? Catalog.MapLocationCard : null, new Color(0.28f, 0.22f, 0.15f, 0.93f));
        static void Apply(Image image, Sprite sprite, Color fallback)
        {
            if (image == null) return;

            // Scene and prefab controls own their visual identity. This helper remains
            // available for the few controls that are created at runtime, but it must
            // never replace a serialized v0.4 sprite after a state transition.
            if (image.sprite != null)
                return;

            image.sprite = sprite;
            image.color = sprite != null ? Color.white : fallback;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
        }
    }
}
