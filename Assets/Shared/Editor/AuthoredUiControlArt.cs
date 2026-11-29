#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Shared.Editor
{
    public static class AuthoredUiControlArt
    {
        public const string Controls = "Assets/GameContent/Art/UI/Controls/";
        public const string Checkmark = Controls + "ink_checkmark.png";
        public const string Thumb = Controls + "stone_thumb.png";
        public const string Fill = Controls + "brush_fill.png";
        public const string Layer = Controls + "ink_layer_marker.png";
        public const string Paper = "Assets/SceneModules/Settlement/Art/UIv04/Generated/settlement_panel_generated.png";

        // Explicit builder hook: only these controls own missing/default art. No layout is written.
        public static void Apply(Scene scene, string page = null)
        {
            var images = All<Image>(scene);
            switch (page ?? scene.name)
            {
                case "Settings":
                    foreach (var slider in All<Slider>(scene).Where(s => s.name == "MusicVolumeSlider" || s.name == "SoundEffectsVolumeSlider"))
                        ApplySlider(slider);
                    foreach (var toggle in All<Toggle>(scene))
                    {
                        if (toggle.name == "HapticsToggle")
                            Bind(toggle.graphic as Image, Checkmark, Image.Type.Simple, true);
                        if (toggle.name == "ChineseLanguageToggle" || toggle.name == "EnglishLanguageToggle")
                            Bind(toggle.graphic as Image, Fill, Image.Type.Simple, false);
                    }
                    break;
                case "Map":
                    foreach (var image in images.Where(i => i.name == "Surface" || i.name == "Dialog"))
                        Bind(image, Paper, Image.Type.Sliced, false);
                    break;
                case "Polishing":
                case "Waxing":
                    foreach (var image in images)
                    {
                        if (image.name == "ProgressFill") Bind(image, Fill, Image.Type.Filled, false);
                        if (image.name == "LayerIndicator_1" || image.name == "LayerIndicator_2" || image.name == "LayerIndicator_3")
                            Bind(image, Layer, Image.Type.Simple, true);
                    }
                    break;
                case "Warehouse":
                    foreach (var scrollbar in All<Scrollbar>(scene))
                        Bind(scrollbar.handleRect != null ? scrollbar.handleRect.GetComponent<Image>() : null, Thumb, Image.Type.Sliced, false, true);
                    break;
            }
        }

        public static void ApplySharedPrefab(GameObject owner)
        {
            if (owner.name == "Slider") ApplySlider(owner.GetComponent<Slider>());
            if (owner.name == "Toggle")
                Bind(owner.GetComponent<Toggle>()?.graphic as Image, Fill, Image.Type.Simple, false);
            if (owner.name == "ProgressBar")
                Bind(owner.transform.Find("Fill")?.GetComponent<Image>(), Fill, Image.Type.Filled, false);
        }

        private static void ApplySlider(Slider slider)
        {
            if (slider == null) return;
            Bind(slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null, Thumb, Image.Type.Simple, true, true);
            Bind(slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null, Fill, Image.Type.Simple, false);
        }

        private static void Bind(Image image, string path, Image.Type type, bool preserveAspect, bool white = false)
        {
            if (image == null || image.sprite != null) return;
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new InvalidOperationException("Missing UI control art: " + path);
            image.type = type;
            image.preserveAspect = preserveAspect;
            if (white) image.color = Color.white;
            EditorUtility.SetDirty(image);
            if (PrefabUtility.IsPartOfPrefabInstance(image))
                PrefabUtility.RecordPrefabInstancePropertyModifications(image);
        }

        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }
}
#endif
