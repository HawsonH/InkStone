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

namespace InkStone.SceneModules.Settings.Editor
{
public static class SettingsSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Settings/Scenes/Settings.unity";
    private const string ArtPath = "Assets/SceneModules/Settings/Art";

    [MenuItem("InkStone/Build Settings Scene")]
    public static void Build()
    {
        ConfigureArtImporters();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("SettingsSceneRoot").AddComponent<SettingsSceneRoot>();
        var canvas = CreateCanvas();
        canvas.transform.SetParent(root.transform, false);
        CreateDimmer(canvas.transform);
        var safeArea = CreateSafeArea(canvas.transform);
        var panel = CreatePanel(safeArea);

        var soundHeader = CreateSpriteImage(panel, "SoundSettingsHeader", Button("btn_sound_settings"));
        SetRect(soundHeader.rectTransform, new Vector2(.5f, .78f), new Vector2(510f, 154f));
        var musicLabel = CreateSpriteImage(panel, "MusicLabel", Button("btn_music"));
        SetRect(musicLabel.rectTransform, new Vector2(.25f, .66f), new Vector2(220f, 160f));
        var musicSlider = CreateVolumeControl(panel, "Music", Control("slider_music"), new Vector2(.62f, .66f));
        var soundLabel = CreateSpriteImage(panel, "SoundEffectsLabel", Button("btn_sound_effects"));
        SetRect(soundLabel.rectTransform, new Vector2(.25f, .55f), new Vector2(220f, 160f));
        var soundSlider = CreateVolumeControl(panel, "SoundEffects", Control("slider_sound_effects"), new Vector2(.62f, .55f));

        var otherHeader = CreateSpriteImage(panel, "OtherSettingsHeader", Button("btn_other_settings"));
        SetRect(otherHeader.rectTransform, new Vector2(.5f, .43f), new Vector2(500f, 165f));
        var help = CreateSpriteButton(panel, "HelpButton", Button("btn_help"), new Vector2(.5f, .33f), new Vector2(610f, 190f));
        var about = CreateSpriteButton(panel, "AboutButton", Button("btn_about"), new Vector2(.5f, .24f), new Vector2(610f, 190f));
        var exit = CreateSpriteButton(panel, "ExitButton", Button("btn_exit"), new Vector2(.5f, .15f), new Vector2(610f, 190f));
        DisablePlaceholder(help);
        DisablePlaceholder(about);
        DisablePlaceholder(exit);

        var back = CreateBackButton(panel, Control("slider_music"));
        var save = CreateSpriteButton(panel, "SaveButton", Button("btn_save"), new Vector2(.70f, .07f), new Vector2(320f, 124f));
        var serialized = new SerializedObject(root);
        serialized.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider.Slider;
        serialized.FindProperty("soundEffectsVolumeSlider").objectReferenceValue = soundSlider.Slider;
        serialized.FindProperty("musicVolumeValueText").objectReferenceValue = musicSlider.Value;
        serialized.FindProperty("soundEffectsVolumeValueText").objectReferenceValue = soundSlider.Value;
        serialized.FindProperty("saveButton").objectReferenceValue = save;
        serialized.FindProperty("backButton").objectReferenceValue = back;
        serialized.FindProperty("helpButton").objectReferenceValue = help;
        serialized.FindProperty("aboutButton").objectReferenceValue = about;
        serialized.FindProperty("exitButton").objectReferenceValue = exit;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Settings modal scene rebuilt from Settings/Art assets.");
    }

    public static void BuildFromCommandLine() => Build();

    private static GameObject CreateCanvas()
    {
        var owner = new GameObject("SettingsOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = owner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;
        var scaler = owner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        return owner;
    }

    private static void CreateDimmer(Transform parent)
    {
        var dimmer = CreateImage(parent, "Dimmer", null, new Color(0f, 0f, 0f, .45f));
        Stretch(dimmer.rectTransform);
        dimmer.raycastTarget = true;
    }

    private static Transform CreateSafeArea(Transform parent)
    {
        var owner = new GameObject("SafeArea", typeof(RectTransform), typeof(SettingsSafeArea));
        owner.transform.SetParent(parent, false);
        Stretch(owner.GetComponent<RectTransform>());
        return owner.transform;
    }

    private static Transform CreatePanel(Transform parent)
    {
        var panel = CreateSpriteImage(parent, "SettingsPanel", Frame("settings_main_panel"));
        panel.preserveAspect = true;
        var rect = panel.rectTransform;
        rect.anchorMin = new Vector2(.06f, .05f);
        rect.anchorMax = new Vector2(.94f, .95f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var fitter = panel.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = panel.sprite.rect.width / panel.sprite.rect.height;
        return panel.transform;
    }

    private static VolumeControl CreateVolumeControl(Transform parent, string name, Sprite frame, Vector2 anchor)
    {
        var owner = CreateSpriteImage(parent, name + "SliderFrame", frame);
        SetRect(owner.rectTransform, anchor, new Vector2(470f, 116f));
        var sliderOwner = new GameObject(name + "VolumeSlider", typeof(RectTransform), typeof(Slider));
        sliderOwner.transform.SetParent(owner.transform, false);
        var sliderRect = sliderOwner.GetComponent<RectTransform>();
        Stretch(sliderRect, new Vector2(40f, 27f), new Vector2(-122f, -27f));
        var background = CreateImage(sliderOwner.transform, "Background", null, new Color(.20f, .17f, .13f, 1f));
        Stretch(background.rectTransform);
        var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(sliderOwner.transform, false);
        Stretch(fillArea, new Vector2(8f, 6f), new Vector2(-8f, -6f));
        var fill = CreateImage(fillArea, "Fill", null, new Color(.78f, .59f, .28f, 1f));
        Stretch(fill.rectTransform);
        var handle = CreateImage(sliderOwner.transform, "Handle", Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd"), new Color(.90f, .70f, .33f, 1f));
        handle.rectTransform.sizeDelta = new Vector2(42f, 42f);
        var slider = sliderOwner.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        var value = CreateText(owner.transform, name + "VolumeValue", "100%", 34, TextAnchor.MiddleRight);
        SetRect(value.rectTransform, new Vector2(.90f, .5f), new Vector2(100f, 70f));
        return new VolumeControl(slider, value);
    }

    private static Button CreateBackButton(Transform parent, Sprite frame)
    {
        var button = CreateSpriteButton(parent, "BackButton", frame, new Vector2(.30f, .07f), new Vector2(320f, 104f));
        button.image.type = Image.Type.Sliced;
        var label = CreateText(button.transform, "Label", "↩  返回", 34, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        return button;
    }

    private static Button CreateSpriteButton(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 size)
    {
        var image = CreateSpriteImage(parent, name, sprite);
        SetRect(image.rectTransform, anchor, size);
        image.preserveAspect = true;
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    private static void DisablePlaceholder(Button button)
    {
        button.interactable = false;
        button.image.color = new Color(1f, 1f, 1f, .52f);
    }

    private static Image CreateSpriteImage(Transform parent, string name, Sprite sprite)
    {
        var image = CreateImage(parent, name, sprite, Color.white);
        image.raycastTarget = false;
        return image;
    }

    private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        owner.transform.SetParent(parent, false);
        var image = owner.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        owner.transform.SetParent(parent, false);
        var text = owner.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = new Color(.15f, .13f, .11f, 1f);
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, Vector2? minimum = null, Vector2? maximum = null)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = minimum ?? Vector2.zero;
        rect.offsetMax = maximum ?? Vector2.zero;
    }

    private static Sprite Button(string name) => LoadSprite($"{ArtPath}/buttons/{name}.png");
    private static Sprite Control(string name) => LoadSprite($"{ArtPath}/controls/{name}.png");
    private static Sprite Frame(string name) => LoadSprite($"{ArtPath}/frames/{name}.png");

    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new InvalidOperationException($"Settings sprite was not imported: {path}");
        return sprite;
    }

    private static void ConfigureArtImporters()
    {
        ConfigureSprite($"{ArtPath}/frames/settings_main_panel.png", 2048, Vector4.zero);
        foreach (var path in Directory.GetFiles($"{ArtPath}/buttons", "*.png")) ConfigureSprite(path.Replace('\\', '/'), 1024, Vector4.zero);
        foreach (var path in Directory.GetFiles($"{ArtPath}/controls", "*.png")) ConfigureSprite(path.Replace('\\', '/'), 1024, new Vector4(140f, 70f, 140f, 70f));
        ConfigureSprite($"{ArtPath}/Resources/Settings/icon_settings_gear.png", 256, Vector4.zero);
    }

    private static void ConfigureSprite(string path, int maxSize, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maxSize;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static void EnsureBuildSettings()
    {
        if (EditorBuildSettings.scenes.All(item => !string.Equals(item.path, ScenePath, StringComparison.OrdinalIgnoreCase)))
        {
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true))
                .ToArray();
        }
    }

    private readonly struct VolumeControl
    {
        public VolumeControl(Slider slider, Text value)
        {
            Slider = slider;
            Value = value;
        }

        public Slider Slider { get; }
        public Text Value { get; }
    }
}
}
#endif