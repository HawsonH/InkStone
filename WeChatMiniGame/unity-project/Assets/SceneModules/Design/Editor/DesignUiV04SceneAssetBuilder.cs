#if UNITY_EDITOR
using System;
using System.Linq;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.Design.Editor
{
/// <summary>One-time v0.4 visual replacement. Runtime only binds catalog data.</summary>
public static class DesignUiV04SceneAssetBuilder
{
    private const string ScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";
    private const string ArtRoot = "Assets/SceneModules/Design/Art/UIv04/";
    private const string InstructionPanelPath =
        "Assets/SceneModules/MaterialSelection/Art/StoneSelection/main_stone_selection_panel.png";

    [MenuItem("InkStone/Replace Design UI With v0.4")]
    public static void Replace()
    {
        Configure(ArtRoot + "design_background.png", false);
        Configure(ArtRoot + "design_scroll_frame.png", false);
        Configure(ArtRoot + "button_return.png", false);
        Configure(ArtRoot + "button_start.png", false);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindFirstObjectByType<DesignSceneRoot>();
        if (root == null) throw new InvalidOperationException("DesignSceneRoot is missing.");

        var background = Find<SpriteRenderer>(scene, "Background");
        if (background == null) throw new InvalidOperationException("Design Background is missing.");
        var backgroundSprite = Load("design_background.png");
        background.sprite = backgroundSprite;
        background.color = Color.white;

        var stack = UnityEngine.Object.FindFirstObjectByType<DesignCardStack>();
        if (stack == null) throw new InvalidOperationException("DesignCardStack is missing.");
        EnsureOrbitItems(stack);
        var paper = Load("design_scroll_frame.png");
        var firstSheet = stack.GetComponentsInChildren<DesignDrawingSheet>(true).FirstOrDefault();
        if (firstSheet != null) firstSheet.SetPaperSprite(paper);

        var canvas = EnsureCanvas(scene);
        var safe = EnsureSafeArea(canvas.transform);
        var instruction = EnsureText(safe, "InstructionText", new Vector2(.5f, .23f), new Vector2(600f, 158f), 24);
        ConfigureInstruction(instruction, true);
        var panel = EnsureInstructionPanel(safe, instruction, true);
        var feedback = EnsureFeedbackText(safe, true);
        var header = EnsureInstructionHeader(panel, instruction, feedback);

        var returnButton = EnsureButton(safe, "ReturnButton", Load("button_return.png"), "返回",
            new Vector2(.16f, .09f), new Vector2(210f, 94f), true);
        var confirm = EnsureConfirmButton(scene, safe, true);

        var rootSerialized = new SerializedObject(root);
        rootSerialized.FindProperty("backgroundRenderer").objectReferenceValue = background;
        rootSerialized.FindProperty("backgroundSprite").objectReferenceValue = backgroundSprite;
        rootSerialized.FindProperty("paperSprite").objectReferenceValue = paper;
        rootSerialized.FindProperty("confirmButton").objectReferenceValue = confirm;
        rootSerialized.FindProperty("returnButton").objectReferenceValue = returnButton;
        rootSerialized.FindProperty("instructionText").objectReferenceValue = instruction;
        rootSerialized.FindProperty("instructionHeader").objectReferenceValue = header;
        rootSerialized.FindProperty("feedbackText").objectReferenceValue = feedback;
        rootSerialized.ApplyModifiedPropertiesWithoutUndo();

        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var sceneCamera = SceneModuleViewport.EnsureCamera(scene);
        // Design uses world-space SpriteRenderers for the background and stacked drawing sheets.
        sceneCamera.cullingMask = ~0;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("InkStone/Design/Migrate Confirm Button And Instruction Panel")]
    public static void MigrateConfirmButtonAndInstructionPanel()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindFirstObjectByType<DesignSceneRoot>();
        if (root == null) throw new InvalidOperationException("DesignSceneRoot is missing.");
        var canvas = EnsureCanvas(scene);
        var safe = EnsureSafeArea(canvas.transform);
        var stack = UnityEngine.Object.FindFirstObjectByType<DesignCardStack>();
        if (stack == null) throw new InvalidOperationException("DesignCardStack is missing.");
        EnsureOrbitItems(stack);
        var instruction = EnsureText(safe, "InstructionText", new Vector2(.5f, .23f), new Vector2(600f, 158f), 24);
        ConfigureInstruction(instruction, true);
        var panel = EnsureInstructionPanel(safe, instruction, true);
        var feedback = EnsureFeedbackText(safe, true);
        var header = EnsureInstructionHeader(panel, instruction, feedback);
        var returnButton = EnsureButton(safe, "ReturnButton", Load("button_return.png"), "返回",
            new Vector2(.16f, .09f), new Vector2(210f, 94f), false);
        var confirm = EnsureConfirmButton(scene, safe, true);
        WireControls(root, confirm, returnButton, instruction, header, feedback);
        EnsureEventSystem();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("InkStone/Design/Repair Authored UI References")]
    public static void Build()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = UnityEngine.Object.FindFirstObjectByType<DesignSceneRoot>();
        if (root == null) throw new InvalidOperationException("DesignSceneRoot is missing.");
        var canvas = EnsureCanvas(scene);
        var safe = EnsureSafeArea(canvas.transform);
        var instruction = Require<Text>(safe, "InstructionText");
        var panel = Require<Image>(safe, "InstructionPanel");
        var feedback = EnsureFeedbackText(safe, false);
        var header = EnsureInstructionHeader(panel, instruction, feedback);
        var returnButton = Require<Button>(safe, "ReturnButton");
        var confirm = Require<Button>(safe, "ConfirmButton");
        ConfigureInstruction(instruction, false);
        ConfigureInstructionPanel(panel, false);
        ConfigureButton(returnButton, Load("button_return.png"), "返回", false);
        ConfigureButton(confirm, Load("button_start.png"), "开始雕刻", false);
        WireControls(root, confirm, returnButton, instruction, header, feedback);
        EnsureEventSystem();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static Canvas EnsureCanvas(UnityEngine.SceneManagement.Scene scene)
    {
        var canvas = Find<Canvas>(scene, "DesignV04Canvas");
        if (canvas != null) return canvas;
        var owner = new GameObject("DesignV04Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = owner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;
        var scaler = owner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = .5f;
        return canvas;
    }

    private static void EnsureOrbitItems(DesignCardStack stack)
    {
        var cards = stack.GetComponentsInChildren<DesignDrawingSheet>(true).ToList();
        if (cards.Count == 0)
            throw new InvalidOperationException("DesignCardStack has no authored inkstone display prefab.");

        while (cards.Count < 5)
        {
            var card = UnityEngine.Object.Instantiate(cards[0], stack.transform);
            card.name = "DesignOrbitItem" + cards.Count;
            cards.Add(card);
        }

        foreach (var card in cards)
            card.ApplyInkstoneVisual(null, 5.75f, 6.1f, 30);

        var serialized = new SerializedObject(stack);
        serialized.FindProperty("maximumVisibleCards").intValue = 5;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform EnsureSafeArea(Transform parent)
    {
        var existing = parent.Find("SafeArea") as RectTransform;
        if (existing != null) return existing;
        var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRect)).GetComponent<RectTransform>();
        safe.SetParent(parent, false);
        safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        return safe;
    }

    private static Button EnsureConfirmButton(UnityEngine.SceneManagement.Scene scene, Transform parent, bool applyAuthoredLayout)
    {
        var existing = parent.Find("ConfirmButton")?.GetComponent<Button>();
        if (existing != null)
        {
            ConfigureButton(existing, Load("button_start.png"), "开始雕刻", applyAuthoredLayout);
            return existing;
        }

        var legacy = FindGameObject(scene, "ConfirmButton");
        if (legacy != null)
            UnityEngine.Object.DestroyImmediate(legacy);
        return EnsureButton(parent, "ConfirmButton", Load("button_start.png"), "开始雕刻",
            new Vector2(.78f, .09f), new Vector2(250f, 104f), true);
    }

    private static Button EnsureButton(Transform parent, string name, Sprite sprite, string label, Vector2 anchor, Vector2 size, bool applyAuthoredLayout)
    {
        var existing = parent.Find(name)?.GetComponent<Button>();
        if (existing != null)
        {
            ConfigureButton(existing, sprite, label, applyAuthoredLayout);
            return existing;
        }
        var owner = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        owner.transform.SetParent(parent, false);
        var button = owner.GetComponent<Button>();
        ConfigureButton(button, sprite, label, true);
        var rect = owner.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        return button;
    }

    private static void ConfigureButton(Button button, Sprite sprite, string label, bool applyLayout)
    {
        var image = button.GetComponent<Image>() ?? button.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = Color.white;
        image.raycastTarget = true;
        button.targetGraphic = image;
        var text = EnsureText(button.transform, "Label", new Vector2(.5f, .5f),
            applyLayout ? new Vector2(150f, 56f) : button.GetComponent<RectTransform>().sizeDelta, 28);
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.23f, .16f, .10f, 1f);
        text.fontStyle = FontStyle.Bold;
        text.raycastTarget = false;
        if (applyLayout)
        {
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(150f, 56f);
        }
    }

    private static Image EnsureInstructionPanel(Transform parent, Text instruction, bool applyAuthoredLayout)
    {
        var panel = parent.Find("InstructionPanel")?.GetComponent<Image>();
        if (panel == null)
        {
            var owner = new GameObject("InstructionPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            owner.transform.SetParent(parent, false);
            panel = owner.GetComponent<Image>();
        }
        ConfigureInstructionPanel(panel, applyAuthoredLayout);
        panel.transform.SetSiblingIndex(Mathf.Max(0, instruction.transform.GetSiblingIndex()));
        return panel;
    }

    private static void ConfigureInstructionPanel(Image panel, bool applyAuthoredLayout)
    {
        panel.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(InstructionPanelPath);
        if (panel.sprite == null) throw new InvalidOperationException("Instruction panel art is missing.");
        panel.preserveAspect = true;
        panel.color = Color.white;
        panel.raycastTarget = false;
        if (!applyAuthoredLayout) return;
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .23f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(680f, 230f);
    }

    private static void ConfigureInstruction(Text instruction, bool applyAuthoredLayout)
    {
        instruction.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        instruction.fontSize = 24;
        instruction.alignment = TextAnchor.MiddleCenter;
        instruction.color = new Color(.22f, .16f, .10f, 1f);
        instruction.raycastTarget = false;
        if (!applyAuthoredLayout) return;
        var rect = instruction.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .23f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(600f, 158f);
    }

    private static Text EnsureFeedbackText(Transform parent, bool applyAuthoredLayout)
    {
        var feedback = EnsureText(parent, "DesignFeedbackText", new Vector2(.5f, .37f), new Vector2(620f, 64f), 20);
        feedback.alignment = TextAnchor.MiddleCenter;
        feedback.color = new Color(.65f, .16f, .12f, 1f);
        feedback.raycastTarget = false;
        if (applyAuthoredLayout)
        {
            var rect = feedback.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .37f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(620f, 64f);
        }
        feedback.gameObject.SetActive(false);
        return feedback;
    }

    private static DesignInstructionHeader EnsureInstructionHeader(Image panel, Text instruction, Text feedback)
    {
        var header = panel.GetComponent<DesignInstructionHeader>();
        if (header == null)
            header = panel.gameObject.AddComponent<DesignInstructionHeader>();
        header.Configure(instruction, feedback);
        return header;
    }

    private static void WireControls(DesignSceneRoot root, Button confirm, Button returnButton, Text instruction,
        DesignInstructionHeader header, Text feedback)
    {
        var rootSerialized = new SerializedObject(root);
        rootSerialized.FindProperty("confirmButton").objectReferenceValue = confirm;
        rootSerialized.FindProperty("returnButton").objectReferenceValue = returnButton;
        rootSerialized.FindProperty("instructionText").objectReferenceValue = instruction;
        rootSerialized.FindProperty("instructionHeader").objectReferenceValue = header;
        rootSerialized.FindProperty("feedbackText").objectReferenceValue = feedback;
        rootSerialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Text EnsureText(Transform parent, string name, Vector2 anchor, Vector2 size, int fontSize)
    {
        var existing = parent.Find(name)?.GetComponent<Text>();
        if (existing != null) return existing;
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
        text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static T Find<T>(UnityEngine.SceneManagement.Scene scene, string name) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault(component => component.name == name);

    private static GameObject FindGameObject(UnityEngine.SceneManagement.Scene scene, string name) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(component => component.name == name)?.gameObject;

    private static T Require<T>(Transform parent, string name) where T : Component =>
        parent.Find(name)?.GetComponent<T>() ?? throw new InvalidOperationException($"Design UI object is missing: {name} ({typeof(T).Name}).");

    private static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + name);

    private static void Configure(string path, bool sliced)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing v0.4 design asset: " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096;
        importer.spriteBorder = sliced ? new Vector4(80f, 80f, 80f, 80f) : Vector4.zero;
        importer.SaveAndReimport();
    }
}
}
#endif
