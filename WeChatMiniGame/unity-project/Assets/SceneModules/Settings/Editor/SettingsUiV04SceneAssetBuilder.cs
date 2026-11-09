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
using Object = UnityEngine.Object;

namespace InkStone.SceneModules.Settings.Editor
{
public static class SettingsSceneAssetBuilder
{
    public const string ScenePath = "Assets/SceneModules/Settings/Scenes/Settings.unity";
    private const string V04ArtRoot = "Assets/SceneModules/Settings/Art/UIv04";
    private const string PanelPath = V04ArtRoot + "/settings_main_panel.png";
    private const string MusicIconPath = V04ArtRoot + "/music_icon.png";
    private const string MusicBarPath = V04ArtRoot + "/music_value_bar.png";
    private const string EffectsIconPath = V04ArtRoot + "/effects_icon.png";
    private const string EffectsBarPath = V04ArtRoot + "/effects_value_bar.png";
    private const string ReturnPath = V04ArtRoot + "/button_return.png";
    private const string SavePath = V04ArtRoot + "/button_save.png";

    [MenuItem("InkStone/Settings/Replace With UI v0.4")]
    public static void ReplaceWithUiV04()
    {
        ConfigureArtImporters();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>()
            ?? new GameObject("SettingsSceneRoot").AddComponent<SettingsSceneRoot>();

        RemovePreviousUi(root.transform);
        RemoveExistingCanvas(scene);
        var canvas = CreateCanvas();
        CreateDimmer(canvas.transform);
        var safeArea = CreateSafeArea(canvas.transform);
        var panel = CreatePanel(safeArea);
        CreateText(panel, "PageTitle", "设置", new Vector2(0f, 530f), new Vector2(400f, 70f), 42, FontStyle.Bold);

        var audioGroup = CreateSection(panel, "AudioGroup", new Vector2(0f, 250f), new Vector2(790f, 390f));
        var music = CreateVolumeRow(audioGroup, "Music", "音乐", LoadSprite(MusicIconPath), LoadSprite(MusicBarPath), new Vector2(0f, 86f));
        var effects = CreateVolumeRow(audioGroup, "SoundEffects", "音效", LoadSprite(EffectsIconPath), LoadSprite(EffectsBarPath), new Vector2(0f, -86f));
        var language = CreateLanguageGroup(panel);
        var back = CreateButton(panel, "BackButton", "返回", LoadSprite(ReturnPath), new Vector2(-205f, -650f), new Vector2(300f, 136f));
        var save = CreateButton(panel, "SaveButton", "保存", LoadSprite(SavePath), new Vector2(205f, -650f), new Vector2(300f, 112f));

        WireRoot(root, music, effects, language.Chinese, language.English, save, back);
        EnsureEventSystem();
        InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene, "Settings");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Settings UI v0.4 layout replaced and scene references are wired.");
    }

    public static void ReplaceWithUiV04FromCommandLine() => ReplaceWithUiV04();

    [MenuItem("InkStone/Settings/Repair Authored UI References")]
    public static void Build()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        ConfigureArtImporters();
        if (!File.Exists(ScenePath))
            throw new FileNotFoundException("Settings scene does not exist. Run Replace With UI v0.4 first.", ScenePath);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>()
            ?? throw new InvalidOperationException("SettingsSceneRoot is missing.");
        var canvas = FindCanvas(scene);
        PromoteCanvasToSceneRoot(canvas);
        var music = RequireVolumeControl(canvas.transform, "Music");
        var effects = RequireVolumeControl(canvas.transform, "SoundEffects");
        var chinese = RequireComponent<Toggle>(Find(canvas.transform, "ChineseLanguageToggle"));
        var english = RequireComponent<Toggle>(Find(canvas.transform, "EnglishLanguageToggle"));
        var save = RequireComponent<Button>(Find(canvas.transform, "SaveButton"));
        var back = RequireComponent<Button>(Find(canvas.transform, "BackButton"));

        EnsureButtonLabel(back, "返回");
        EnsureButtonLabel(save, "保存");
        WireRoot(root, music, effects, chinese, english, save, back);
        EnsureEventSystem();
        InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Settings UI v0.4 references were repaired without changing authored layout.");
    }

    public static void BuildFromCommandLine() => Build();

    [MenuItem("InkStone/Settings/Validate Authored UI")]
    public static void Validate()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>()
            ?? throw new InvalidOperationException("SettingsSceneRoot is missing.");
        var canvas = FindCanvas(scene);
        if (canvas.transform.parent != null)
            throw new InvalidOperationException("SettingsOverlayCanvas must be a scene root so its Screen Space Overlay coordinates remain valid.");
        var panel = RequireComponent<Image>(Find(canvas.transform, "SettingsPanel"));
        if (panel.sprite == null || panel.sprite.name != "settings_main_panel")
            throw new InvalidOperationException("SettingsPanel must use the v0.4 main panel sprite.");
        if (panel.rectTransform.sizeDelta != new Vector2(900f, 1500f) || !panel.preserveAspect)
            throw new InvalidOperationException("SettingsPanel must remain at the authored v0.4 dimensions.");
        if (FindOptional(canvas.transform, "HelpButton") != null || FindOptional(canvas.transform, "AboutButton") != null ||
            FindOptional(canvas.transform, "ExitButton") != null || FindOptional(canvas.transform, "OtherGroup") != null)
            throw new InvalidOperationException("Unimplemented settings entries must not be part of the v0.4 UI.");

        var dimmer = RequireComponent<Image>(Find(canvas.transform, "Dimmer"));
        if (!Mathf.Approximately(dimmer.color.a, .45f))
            throw new InvalidOperationException("Settings dimmer opacity must remain at 45 percent.");
        ValidateVolumeRow(canvas.transform, "Music", "music_icon", "music_value_bar");
        ValidateVolumeRow(canvas.transform, "SoundEffects", "effects_icon", "effects_value_bar");
        if (canvas.GetComponentsInChildren<Button>(true).Length != 2)
            throw new InvalidOperationException("Settings v0.4 must expose only the save and return buttons.");

        var serialized = new SerializedObject(root);
        foreach (var propertyName in new[] { "musicVolumeSlider", "soundEffectsVolumeSlider", "musicVolumeValueText", "soundEffectsVolumeValueText", "chineseLanguageToggle", "englishLanguageToggle", "saveButton", "backButton" })
        {
            if (serialized.FindProperty(propertyName).objectReferenceValue == null)
                throw new InvalidOperationException($"SettingsSceneRoot reference is missing: {propertyName}");
        }

        Debug.Log("Settings UI v0.4 validation passed.");
    }

    private static void ValidateVolumeRow(Transform canvas, string name, string iconName, string barName)
    {
        var icon = RequireComponent<Image>(Find(canvas, name + "Icon"));
        var bar = RequireComponent<Image>(Find(canvas, name + "SliderFrame"));
        var slider = RequireComponent<Slider>(Find(canvas, name + "VolumeSlider"));
        if (icon.sprite == null || icon.sprite.name != iconName || bar.sprite == null || bar.sprite.name != barName)
            throw new InvalidOperationException($"{name} row is not fully bound to v0.4 art.");
        if (slider.fillRect == null || slider.handleRect == null)
            throw new InvalidOperationException($"{name} slider binding is incomplete.");
    }

    private static void RemovePreviousUi(Transform root)
    {
        for (var index = root.childCount - 1; index >= 0; index--)
            Object.DestroyImmediate(root.GetChild(index).gameObject);
    }

    private static Canvas CreateCanvas()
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
        return canvas;
    }

    private static Canvas FindCanvas(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
            if (canvas.name == "SettingsOverlayCanvas") return canvas;
        throw new InvalidOperationException("SettingsOverlayCanvas is missing.");
    }

    private static void RemoveExistingCanvas(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "SettingsOverlayCanvas")
            {
                Object.DestroyImmediate(root);
                return;
            }
        }
    }

    private static void PromoteCanvasToSceneRoot(Canvas canvas)
    {
        if (canvas.transform.parent != null)
            canvas.transform.SetParent(null, false);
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
        var panel = CreateSpriteImage(parent, "SettingsPanel", LoadSprite(PanelPath));
        panel.preserveAspect = true;
        Place(panel.rectTransform, Vector2.zero, new Vector2(900f, 1500f));
        return panel.transform;
    }

    private static Transform CreateSection(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var owner = new GameObject(name, typeof(RectTransform));
        owner.transform.SetParent(parent, false);
        Place(owner.GetComponent<RectTransform>(), position, size);
        return owner.transform;
    }

    private static VolumeControl CreateVolumeRow(Transform parent, string name, string label, Sprite iconSprite, Sprite barSprite, Vector2 position)
    {
        var row = CreateSection(parent, name + "Row", position, new Vector2(760f, 126f));
        var icon = CreateSpriteImage(row, name + "Icon", iconSprite);
        icon.preserveAspect = true;
        Place(icon.rectTransform, new Vector2(-292f, 0f), new Vector2(157f, 112f));
        CreateText(row, name + "Label", label, new Vector2(-167f, 0f), new Vector2(100f, 66f), 29, FontStyle.Bold);

        var frame = CreateSpriteImage(row, name + "SliderFrame", barSprite);
        frame.type = Image.Type.Sliced;
        frame.preserveAspect = false;
        Place(frame.rectTransform, new Vector2(98f, 0f), new Vector2(460f, 128f));
        var sliderOwner = new GameObject(name + "VolumeSlider", typeof(RectTransform), typeof(Slider));
        sliderOwner.transform.SetParent(frame.transform, false);
        Stretch(sliderOwner.GetComponent<RectTransform>(), new Vector2(38f, 28f), new Vector2(-124f, -28f));

        var background = CreateImage(sliderOwner.transform, "Background", null, new Color(.18f, .14f, .12f, .88f));
        Stretch(background.rectTransform);
        background.raycastTarget = false;
        var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(sliderOwner.transform, false);
        Stretch(fillArea, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        var fill = CreateImage(fillArea, "Fill", null, new Color(.61f, .18f, .13f, .95f));
        Stretch(fill.rectTransform);
        fill.raycastTarget = false;
        var handle = CreateImage(sliderOwner.transform, "Handle", null, new Color(.96f, .90f, .77f, 1f));
        handle.rectTransform.anchorMin = new Vector2(0f, .5f);
        handle.rectTransform.anchorMax = new Vector2(0f, .5f);
        handle.rectTransform.pivot = new Vector2(.5f, .5f);
        handle.rectTransform.sizeDelta = new Vector2(42f, 42f);
        handle.raycastTarget = false;
        var slider = sliderOwner.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        var value = CreateText(frame.transform, name + "VolumeValue", "100%", new Vector2(176f, 0f), new Vector2(104f, 64f), 27, FontStyle.Bold);
        return new VolumeControl(slider, value);
    }

    private static LanguageControls CreateLanguageGroup(Transform parent)
    {
        var section = CreateSection(parent, "LanguageGroup", new Vector2(0f, -120f), new Vector2(740f, 210f));
        CreateText(section, "LanguageTitle", "语言", new Vector2(0f, 67f), new Vector2(180f, 56f), 31, FontStyle.Bold);
        var owner = new GameObject("LanguageToggleGroup", typeof(RectTransform), typeof(ToggleGroup));
        owner.transform.SetParent(section, false);
        Place(owner.GetComponent<RectTransform>(), new Vector2(0f, -40f), new Vector2(700f, 100f));
        var chinese = CreateLanguageToggle(owner.transform, "ChineseLanguageToggle", "中文", new Vector2(-175f, 0f));
        var english = CreateLanguageToggle(owner.transform, "EnglishLanguageToggle", "English", new Vector2(175f, 0f));
        var group = owner.GetComponent<ToggleGroup>();
        group.allowSwitchOff = false;
        chinese.group = group;
        english.group = group;
        return new LanguageControls(chinese, english);
    }

    private static Toggle CreateLanguageToggle(Transform parent, string name, string label, Vector2 position)
    {
        var image = CreateSpriteImage(parent, name, LoadSprite(MusicBarPath));
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.raycastTarget = true;
        Place(image.rectTransform, position, new Vector2(310f, 94f));
        var toggle = image.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = image;
        var selected = CreateImage(image.transform, "Selected", null, new Color(.55f, .12f, .09f, .26f));
        Stretch(selected.rectTransform, new Vector2(14f, 14f), new Vector2(-14f, -14f));
        selected.raycastTarget = false;
        toggle.graphic = selected;
        CreateText(image.transform, "Label", label, Vector2.zero, new Vector2(200f, 58f), 28, FontStyle.Bold);
        return toggle;
    }

    private static Button CreateButton(Transform parent, string name, string label, Sprite sprite, Vector2 position, Vector2 size)
    {
        var image = CreateSpriteImage(parent, name, sprite);
        image.preserveAspect = true;
        image.raycastTarget = true;
        Place(image.rectTransform, position, size);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        CreateText(image.transform, "Label", label, Vector2.zero, new Vector2(150f, 56f), 28, FontStyle.Bold);
        return button;
    }

    private static void EnsureButtonLabel(Button button, string content)
    {
        var image = button.GetComponent<Image>() ?? throw new InvalidOperationException($"Settings button '{button.name}' is missing Image.");
        image.raycastTarget = true;
        button.targetGraphic = image;
        var label = button.GetComponentsInChildren<Text>(true).FirstOrDefault(item => item.name == "Label");
        if (label == null)
            label = CreateText(button.transform, "Label", content, Vector2.zero, new Vector2(150f, 56f), 28, FontStyle.Bold);
        label.text = content;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(.13f, .11f, .10f, 1f);
        label.fontStyle = FontStyle.Bold;
        label.raycastTarget = false;
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(150f, 56f);
    }

    private static void WireRoot(SettingsSceneRoot root, VolumeControl music, VolumeControl effects, Toggle chinese, Toggle english, Button save, Button back)
    {
        var serialized = new SerializedObject(root);
        Set(serialized, "musicVolumeSlider", music.Slider);
        Set(serialized, "soundEffectsVolumeSlider", effects.Slider);
        Set(serialized, "musicVolumeValueText", music.Value);
        Set(serialized, "soundEffectsVolumeValueText", effects.Value);
        Set(serialized, "chineseLanguageToggle", chinese);
        Set(serialized, "englishLanguageToggle", english);
        var panel = Find(FindCanvas(root.gameObject.scene).transform, "SettingsPanel");
        Set(serialized, "hapticsToggle", EnsureHapticsToggle(panel));
        Set(serialized, "saveButton", save);
        Set(serialized, "backButton", back);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Toggle EnsureHapticsToggle(Transform panel)
    {
        var existing = FindOptional(panel, "HapticsToggle");
        if (existing != null) return existing.GetComponent<Toggle>();
        var row = CreateSection(panel, "HapticsRow", new Vector2(0f, -340f), new Vector2(560f, 96f));
        var label = CreateText(row, "HapticsLabel", "震动", new Vector2(-90f, 0f), new Vector2(300f, 64f), 31, FontStyle.Bold);
        InkStone.Shared.LocalizedText.Set(label, "震动");
        var box = CreateImage(row, "HapticsToggle", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"), new Color(.9f, .86f, .72f));
        box.type = Image.Type.Sliced;
        box.raycastTarget = true;
        Place(box.rectTransform, new Vector2(180f, 0f), new Vector2(64f, 64f));
        var check = CreateImage(box.transform, "Checkmark", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"), new Color(.25f, .16f, .11f));
        check.raycastTarget = false;
        Place(check.rectTransform, Vector2.zero, new Vector2(48f, 48f));
        var toggle = box.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = box;
        toggle.graphic = check;
        toggle.isOn = true;
        return toggle;
    }

    private static VolumeControl RequireVolumeControl(Transform canvas, string name) => new(RequireComponent<Slider>(Find(canvas, name + "VolumeSlider")), RequireComponent<Text>(Find(canvas, name + "VolumeValue")));

    private static void Set(SerializedObject serialized, string propertyName, Object value)
    {
        var property = serialized.FindProperty(propertyName) ?? throw new InvalidOperationException($"SettingsSceneRoot property is missing: {propertyName}");
        property.objectReferenceValue = value;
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

    private static Text CreateText(Transform parent, string name, string content, Vector2 position, Vector2 size, int fontSize, FontStyle style)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        owner.transform.SetParent(parent, false);
        var text = owner.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.13f, .11f, .10f, 1f);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        Place(text.rectTransform, position, size);
        return text;
    }

    private static Transform Find(Transform parent, string name) => FindOptional(parent, name) ?? throw new InvalidOperationException($"Settings UI object is missing: {name}");

    private static Transform FindOptional(Transform parent, string name) => parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == name);

    private static T RequireComponent<T>(Transform owner) where T : Component => owner.GetComponent<T>() ?? throw new InvalidOperationException($"Settings UI object '{owner.name}' is missing {typeof(T).Name}.");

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

    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new InvalidOperationException($"Settings v0.4 sprite was not imported: {path}");
        return sprite;
    }

    private static void ConfigureArtImporters()
    {
        ConfigureSprite(PanelPath, 4096, Vector4.zero);
        ConfigureSprite(MusicIconPath, 1024, Vector4.zero);
        ConfigureSprite(EffectsIconPath, 1024, Vector4.zero);
        ConfigureSprite(MusicBarPath, 1024, new Vector4(54f, 36f, 54f, 36f));
        ConfigureSprite(EffectsBarPath, 1024, new Vector4(54f, 36f, 54f, 36f));
        ConfigureSprite(ReturnPath, 1024, Vector4.zero);
        ConfigureSprite(SavePath, 1024, Vector4.zero);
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

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static void EnsureBuildSettings()
    {
        if (EditorBuildSettings.scenes.All(item => !string.Equals(item.path, ScenePath, StringComparison.OrdinalIgnoreCase)))
        {
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
    }

    private readonly struct VolumeControl
    {
        public VolumeControl(Slider slider, Text value) { Slider = slider; Value = value; }
        public Slider Slider { get; }
        public Text Value { get; }
    }

    private readonly struct LanguageControls
    {
        public LanguageControls(Toggle chinese, Toggle english) { Chinese = chinese; English = english; }
        public Toggle Chinese { get; }
        public Toggle English { get; }
    }
}
}
#endif
