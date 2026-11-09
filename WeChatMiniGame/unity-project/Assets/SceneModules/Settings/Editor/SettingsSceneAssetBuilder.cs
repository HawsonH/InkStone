#if false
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

        var audioGroup = CreateSection(panel, "AudioGroup", new Vector2(0f, 365f), new Vector2(760f, 430f));
        var soundHeader = CreateText(audioGroup, "SoundSettingsHeader", "音效设置", 31, TextAnchor.MiddleCenter);
        Place(soundHeader.rectTransform, new Vector2(0f, 170f), new Vector2(520f, 54f));
        soundHeader.fontStyle = FontStyle.Bold;
        var musicLabel = CreateText(audioGroup, "MusicLabel", "音乐", 27, TextAnchor.MiddleLeft);
        Place(musicLabel.rectTransform, new Vector2(-280f, 58f), new Vector2(130f, 58f));
        musicLabel.fontStyle = FontStyle.Bold;
        var musicSlider = CreateVolumeControl(audioGroup, "Music", Control("slider_music"), new Vector2(95f, 58f));
        var soundLabel = CreateText(audioGroup, "SoundEffectsLabel", "音效", 27, TextAnchor.MiddleLeft);
        Place(soundLabel.rectTransform, new Vector2(-280f, -92f), new Vector2(130f, 58f));
        soundLabel.fontStyle = FontStyle.Bold;
        var soundSlider = CreateVolumeControl(audioGroup, "SoundEffects", Control("slider_sound_effects"), new Vector2(95f, -92f));
        CreateSeparator(panel, "AudioLanguageSeparator", 120f);

        var languageSection = CreateSection(panel, "LanguageGroup", new Vector2(0f, -10f), new Vector2(760f, 230f));
        var languageTitle = CreateText(languageSection, "LanguageTitle", "语言", 30, TextAnchor.MiddleCenter);
        Place(languageTitle.rectTransform, new Vector2(0f, 74f), new Vector2(520f, 54f));
        languageTitle.fontStyle = FontStyle.Bold;
        var languageGroup = new GameObject("LanguageToggleGroup", typeof(RectTransform), typeof(ToggleGroup));
        languageGroup.transform.SetParent(languageSection, false);
        Place(languageGroup.GetComponent<RectTransform>(), new Vector2(0f, -38f), new Vector2(620f, 92f));
        var chineseLanguage = CreateLanguageToggle(languageGroup.transform, "ChineseLanguageToggle", "中文", new Vector2(-150f, 0f));
        var englishLanguage = CreateLanguageToggle(languageGroup.transform, "EnglishLanguageToggle", "English", new Vector2(150f, 0f));
        var toggleGroup = languageGroup.GetComponent<ToggleGroup>();
        chineseLanguage.group = toggleGroup;
        englishLanguage.group = toggleGroup;
        toggleGroup.allowSwitchOff = false;

        CreateSeparator(panel, "LanguageOtherSeparator", -160f);
        var otherSection = CreateSection(panel, "OtherGroup", new Vector2(0f, -330f), new Vector2(760f, 260f));
        var otherHeader = CreateText(otherSection, "OtherSettingsHeader", "其他设置", 30, TextAnchor.MiddleCenter);
        Place(otherHeader.rectTransform, new Vector2(0f, 82f), new Vector2(520f, 54f));
        otherHeader.fontStyle = FontStyle.Bold;
        var help = CreateSpriteButton(otherSection, "HelpButton", Button("btn_help"), new Vector2(.5f, .5f), new Vector2(225f, 94f));
        Place(help.GetComponent<RectTransform>(), new Vector2(-250f, -38f), new Vector2(225f, 94f));
        var about = CreateSpriteButton(otherSection, "AboutButton", Button("btn_about"), new Vector2(.5f, .5f), new Vector2(225f, 94f));
        Place(about.GetComponent<RectTransform>(), new Vector2(0f, -38f), new Vector2(225f, 94f));
        var exit = CreateSpriteButton(otherSection, "ExitButton", Button("btn_exit"), new Vector2(.5f, .5f), new Vector2(225f, 94f));
        Place(exit.GetComponent<RectTransform>(), new Vector2(250f, -38f), new Vector2(225f, 94f));
        DisablePlaceholder(help);
        DisablePlaceholder(about);
        DisablePlaceholder(exit);

        var back = CreateBackButton(panel, Control("slider_music"));
        var save = CreateSpriteButton(panel, "SaveButton", Button("btn_save"), new Vector2(.5f, .5f), new Vector2(320f, 104f));
        Place(save.GetComponent<RectTransform>(), new Vector2(205f, -655f), new Vector2(320f, 104f));
        var serialized = new SerializedObject(root);
        serialized.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider.Slider;
        serialized.FindProperty("soundEffectsVolumeSlider").objectReferenceValue = soundSlider.Slider;
        serialized.FindProperty("musicVolumeValueText").objectReferenceValue = musicSlider.Value;
        serialized.FindProperty("soundEffectsVolumeValueText").objectReferenceValue = soundSlider.Value;
        serialized.FindProperty("chineseLanguageToggle").objectReferenceValue = chineseLanguage;
        serialized.FindProperty("englishLanguageToggle").objectReferenceValue = englishLanguage;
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
        panel.type = Image.Type.Simple;
        panel.preserveAspect = true;
        var rect = panel.rectTransform;
        SetRect(rect, new Vector2(.5f, .5f), new Vector2(920f, 1600f));
        return panel.transform;
    }

    private static Transform CreateSection(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var section = new GameObject(name, typeof(RectTransform));
        section.transform.SetParent(parent, false);
        Place(section.GetComponent<RectTransform>(), position, size);
        return section.transform;
    }

    private static void CreateSeparator(Transform parent, string name, float y)
    {
        var separator = CreateImage(parent, name, null, new Color(.32f, .27f, .22f, .28f));
        Place(separator.rectTransform, new Vector2(0f, y), new Vector2(690f, 3f));
        separator.raycastTarget = false;
    }

    private static VolumeControl CreateVolumeControl(Transform parent, string name, Sprite frame, Vector2 position)
    {
        var owner = CreateSpriteImage(parent, name + "SliderFrame", frame);
        owner.type = Image.Type.Sliced;
        owner.preserveAspect = false;
        Place(owner.rectTransform, position, new Vector2(520f, 104f));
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
        var handle = CreateImage(sliderOwner.transform, "Handle", null, new Color(.90f, .70f, .33f, 1f));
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
        var button = CreateSpriteButton(parent, "BackButton", frame, new Vector2(.5f, .5f), new Vector2(320f, 104f));
        Place(button.GetComponent<RectTransform>(), new Vector2(-205f, -655f), new Vector2(320f, 104f));
        button.image.type = Image.Type.Sliced;
        var label = CreateText(button.transform, "Label", "返回", 32, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        return button;
    }

    private static Toggle CreateLanguageToggle(Transform parent, string name, string label, Vector2 position)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Toggle));
        owner.transform.SetParent(parent, false);
        var rect = owner.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(270f, 82f);
        var image = owner.GetComponent<Image>();
        image.sprite = Control("slider_music");
        image.type = Image.Type.Sliced;
        image.color = new Color(.82f, .75f, .62f, 1f);
        var checkmark = CreateImage(owner.transform, "Selected", null, new Color(.62f, .40f, .12f, .32f));
        Stretch(checkmark.rectTransform, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        checkmark.raycastTarget = false;
        var text = CreateText(owner.transform, "Label", label, 28, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        text.fontStyle = FontStyle.Bold;
        text.raycastTarget = false;
        var toggle = owner.GetComponent<Toggle>();
        toggle.targetGraphic = image;
        toggle.graphic = checkmark;
        return toggle;
    }

    private static Text AddCaption(Transform parent, string label, int fontSize)
    {
        var background = CreateImage(parent, "CaptionBackground", null, new Color(.93f, .89f, .78f, .78f));
        Stretch(background.rectTransform, new Vector2(20f, 22f), new Vector2(-20f, -22f));
        background.raycastTarget = false;
        var text = CreateText(parent, "Caption", label, fontSize, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        text.fontStyle = FontStyle.Bold;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateSpriteButton(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 size)
    {
        var image = CreateSpriteImage(parent, name, sprite);
        SetRect(image.rectTransform, anchor, size);
        image.type = Image.Type.Simple;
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

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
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
        ConfigureSprite($"{ArtPath}/frames/settings_main_panel.png", 4096, Vector4.zero);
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
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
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
