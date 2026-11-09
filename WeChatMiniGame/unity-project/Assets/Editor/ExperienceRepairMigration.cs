using System;
using System.Collections.Generic;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.SceneModules.Carving;
using InkStone.SceneModules.CraftPresentation;
using InkStone.SceneModules.PolishingWaxing;
using InkStone.SceneModules.Settlement;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Explicit local migration. Routine builders must not call this layout replacement.</summary>
public static class ExperienceRepairMigration
{
    private const string SharedArt = "Assets/SceneModules/CraftPresentation/Art/UIv04/";
    private const string PathRoot = "Assets/SceneModules/CraftPresentation/Resources/HandmakeInkstone/CarvingPaths/";

    [MenuItem("InkStone/Repair/Apply Language And Process Experience Migration")]
    public static void Apply()
    {
        LanguageState.Set(InkStone.Global.Contracts.Localization.GameLanguage.ChineseSimplified);
        AddInitialCarvingPaths();
        foreach (var entry in EditorBuildSettings.scenes.Where(entry => entry.enabled))
        {
            var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            if (entry.path.EndsWith("/MaterialSelection.unity", StringComparison.Ordinal))
            {
                EnlargeSelectionText(scene);
                foreach (var button in Components<Button>(scene)) InsetButtonLabel(button);
            }
            if (entry.path.EndsWith("/Carving.unity", StringComparison.Ordinal)) RepairCarving(scene);
            if (entry.path.EndsWith("/Polishing.unity", StringComparison.Ordinal)) RepairScratch(scene, false);
            if (entry.path.EndsWith("/Waxing.unity", StringComparison.Ordinal)) RepairScratch(scene, true);
            if (entry.path.EndsWith("/Settlement.unity", StringComparison.Ordinal)) SimplifySettlement(scene);
            if (entry.path.EndsWith("/Order.unity", StringComparison.Ordinal)) RepairOrderFooters(Components<Text>(scene));
            BindStaticText(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        foreach (var folder in new[] { "Assets/SceneModules/Order/Prefabs", "Assets/SceneModules/MaterialSelection/Prefabs" })
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (folder.Contains("/Order/")) RepairOrderFooters(root.GetComponentsInChildren<Text>(true));
                    foreach (var text in root.GetComponentsInChildren<Text>(true)) BindText(text);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
        Debug.Log("Experience migration complete: explicit text bindings, draft transitions and local process layout.");
    }

    private static void RepairOrderFooters(IEnumerable<Text> texts)
    {
        foreach (var text in texts)
        {
            if (text.name == "Label" && text.GetComponentInParent<Button>() is Button button)
                InsetButtonLabel(button);
            if (text.name == "Title" && text.transform.parent.GetComponent<Image>() != null &&
                text.transform.parent.GetComponentInChildren<Button>()?.name == "SubmitButton")
            {
                text.rectTransform.sizeDelta = new Vector2(620f, 44f);
                text.rectTransform.anchoredPosition = new Vector2(50f, 112f);
                text.fontSize = 27;
            }
            if (text.name == "Description")
            {
                text.rectTransform.sizeDelta = new Vector2(620f, 44f);
                text.rectTransform.anchoredPosition = new Vector2(50f, 66f);
            }
            if (text.name == "Availability")
            {
                text.rectTransform.sizeDelta = new Vector2(420f, 70f);
                text.rectTransform.anchoredPosition = new Vector2(90f, -116f);
                text.fontSize = 17;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            if (text.name == "Reward")
            {
                text.rectTransform.sizeDelta = new Vector2(220f, 64f);
                text.rectTransform.anchoredPosition = new Vector2(-235f, -116f);
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }
    }

    private static void InsetButtonLabel(Button button)
    {
        var label = button.GetComponentsInChildren<Text>(true).FirstOrDefault(text => text.name == "Label");
        if (label == null) return;
        label.rectTransform.anchorMin = new Vector2(.45f, .16f);
        label.rectTransform.anchorMax = new Vector2(.90f, .84f);
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.fontSize = 21;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 15;
        label.resizeTextMaxSize = 23;
        label.raycastTarget = false;
    }

    private static void BindStaticText(Scene scene)
    {
        foreach (var text in Components<Text>(scene)) BindText(text);
        foreach (var mesh in Components<TextMesh>(scene))
        {
            if (mesh.GetComponent<LocalizedTextMesh>() != null) continue;
            LocalizedText.Set(mesh, mesh.text);
        }
    }

    private static void BindText(Text text)
    {
        if (text.GetComponent<LocalizedText>() != null) return;
        var key = text.text ?? string.Empty;
        var binding = text.gameObject.AddComponent<LocalizedText>();
        var serialized = new SerializedObject(binding);
        serialized.FindProperty("key").stringValue = key;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        binding.Bind(key);
    }

    private static void EnlargeSelectionText(Scene scene)
    {
        foreach (var text in Components<Text>(scene))
        {
            switch (text.name)
            {
                case "SelectedName":
                    text.fontSize = 36;
                    text.rectTransform.sizeDelta = new Vector2(664f, 58f);
                    text.rectTransform.anchoredPosition = new Vector2(118f, -70f);
                    break;
                case "SelectedQuality":
                    text.fontSize = 28;
                    text.rectTransform.sizeDelta = new Vector2(664f, 44f);
                    break;
                case "SelectedScore":
                    text.fontSize = 28;
                    text.rectTransform.sizeDelta = new Vector2(664f, 44f);
                    break;
                case "SelectedDescription":
                    text.fontSize = 26;
                    text.rectTransform.pivot = new Vector2(0f, 0f);
                    text.rectTransform.anchoredPosition = new Vector2(118f, 42f);
                    text.rectTransform.sizeDelta = new Vector2(-236f, 96f);
                    break;
            }
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
    }

    private static void RepairCarving(Scene scene)
    {
        var workbench = Components<HandmakeWorkbench>(scene).Single();
        var root = Components<CarvingSceneRoot>(scene).Single();
        var safe = Components<RectTransform>(scene).First(rect => rect.name == "SafeArea" && rect.GetComponentInParent<Canvas>() != null);
        var area = EnsureRect(safe, "StoneWorkArea");
        Area(area, new Vector2(.06f, .20f), new Vector2(.79f, .84f));
        Reference(workbench, "stoneWorkArea", area);
        Reference(root, "workbench", workbench);
        InkStone.SceneModules.Carving.Editor.CarvingUiV04SceneAssetBuilder.RemoveProgress(scene);
        var feedback = Components<Text>(scene).First(text => text.name == "Stage");
        feedback.rectTransform.sizeDelta = new Vector2(820f, 84f);
        feedback.horizontalOverflow = HorizontalWrapMode.Wrap;
        feedback.fontSize = 24;
        var pointer = Components<WorkbenchToolPointer>(scene).FirstOrDefault();
        if (pointer != null) Reference(pointer, "interactionSurface", workbench.StoneSurface);
    }

    private static void RepairScratch(Scene scene, bool waxing)
    {
        var root = Components<SequentialScratchSceneRoot>(scene).Single();
        var safe = Components<RectTransform>(scene).First(rect => rect.name == "SafeArea");
        var area = EnsureRect(safe, "StoneWorkArea");
        Area(area, new Vector2(.06f, .20f), new Vector2(waxing ? .79f : .94f, .80f));
        Reference(root, "stoneWorkArea", area);
        var serialized = new SerializedObject(root);
        var fill = (Image)serialized.FindProperty("progressFill").objectReferenceValue;
        var percent = (Text)serialized.FindProperty("progressLabel").objectReferenceValue;
        var stage = (Text)serialized.FindProperty("stageLabel").objectReferenceValue;
        var instruction = (Text)serialized.FindProperty("instructionLabel").objectReferenceValue;
        var obsoletePanel = Components<Image>(scene).FirstOrDefault(image => image.name == "ProgressPanel");
        if (obsoletePanel != null && obsoletePanel.transform.childCount == 0)
            UnityEngine.Object.DestroyImmediate(obsoletePanel.gameObject);
        foreach (var label in Components<Text>(scene).Where(text => text.name == "ProcessTitle" || text.name == "InstructionLabel" ||
                     (text.name == "Label" && text.GetComponentInParent<Button>() != null)))
            label.color = new Color(.18f, .12f, .075f, 1f);
        Place(stage.rectTransform, safe, new Vector2(.46f, .86f), new Vector2(860f, 54f));
        Place(instruction.rectTransform, safe, new Vector2(.46f, .17f), new Vector2(860f, 52f));
        if (waxing)
        {
            var track = fill.transform.parent.GetComponent<Image>();
            VerticalProgress(track, fill, percent);
            serialized.FindProperty("progressFillMethod").enumValueIndex = (int)Image.FillMethod.Horizontal;
            serialized.FindProperty("progressFillOrigin").intValue = (int)Image.OriginHorizontal.Left;
        }
        else
        {
            var panel = fill.transform.parent as RectTransform;
            Place(panel, safe, new Vector2(.5f, .79f), new Vector2(820f, 82f));
            Place(percent.rectTransform, safe, new Vector2(.5f, .735f), new Vector2(380f, 48f));
            // Keep the stone below the top progress bar with a reference-pixel gap.
            Area(area, new Vector2(.06f, .20f), new Vector2(.94f, .69f));
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var indicators = Components<Image>(scene).Where(image => image.name.StartsWith("LayerIndicator_", StringComparison.Ordinal)).ToArray();
        for (var index = 0; index < indicators.Length; index++)
            Place(indicators[index].rectTransform, safe, new Vector2(.5f, .12f), new Vector2(22f, 22f),
                new Vector2((index - (indicators.Length - 1) * .5f) * 42f, 0f));
    }

    private static void VerticalProgress(Image back, Image fill, Text percent)
    {
        var safe = back.GetComponentInParent<Canvas>().GetComponentsInChildren<RectTransform>(true).First(rect => rect.name == "SafeArea");
        var frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SharedArt + "progress_brush_vertical.png");
        Place(back.rectTransform, safe, new Vector2(.91f, .56f), new Vector2(108f, 780f));
        back.rectTransform.localRotation = Quaternion.identity;
        back.sprite = null;
        back.color = Color.clear;
        back.raycastTarget = false;
        var frame = EnsureRect(back.transform, "ProgressOuterFrame");
        Place(frame, back.transform, new Vector2(.5f, .5f), new Vector2(780f, 108f));
        frame.localRotation = Quaternion.Euler(0f, 0f, 90f);
        var frameImage = frame.GetComponent<Image>() ?? frame.gameObject.AddComponent<Image>();
        frameImage.sprite = frameSprite;
        frameImage.color = Color.white;
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = false;
        Place(fill.rectTransform, back.transform, new Vector2(.5f, .5f), new Vector2(646f, 54f));
        fill.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.raycastTarget = false;
        frame.SetAsLastSibling();
        Place(percent.rectTransform, safe, new Vector2(.91f, .56f), new Vector2(150f, 48f), new Vector2(0f, -430f));
        percent.fontSize = 28;
        percent.alignment = TextAnchor.MiddleCenter;
        percent.raycastTarget = false;
    }

    private static void SimplifySettlement(Scene scene)
    {
        var root = Components<SettlementSceneRoot>(scene).Single();
        var score = Components<Text>(scene).FirstOrDefault(text => text.name == "ScoreText");
        Reference(root, "scoreText", null);
        if (score != null) UnityEngine.Object.DestroyImmediate(score.gameObject);
        var panel = Components<RectTransform>(scene).First(rect => rect.name == "SettlementPanel");
        foreach (var button in Components<Button>(scene)) InsetButtonLabel(button);
        LocalizedText.Set(Components<Text>(scene).Single(text => text.name == "DetailText"), "材质：--\n纹样：--");
        Place(Components<Text>(scene).Single(text => text.name == "InkstoneNameText").rectTransform, panel,
            new Vector2(.5f, .77f), new Vector2(660f, 72f));
        var preview = Components<RectTransform>(scene).Single(rect => rect.name == "FinishedPreviewCard");
        Place(preview, panel,
            new Vector2(.5f, .58f), new Vector2(620f, 640f));
        var previewFrame = preview.GetComponent<Image>();
        if (previewFrame != null)
        {
            previewFrame.sprite = null;
            previewFrame.color = Color.clear;
            previewFrame.raycastTarget = false;
        }
        var finished = Components<Image>(scene).Single(image => image.name == "FinishedInkstoneVisual");
        finished.rectTransform.anchorMin = Vector2.zero;
        finished.rectTransform.anchorMax = Vector2.one;
        finished.rectTransform.offsetMin = new Vector2(24f, 24f);
        finished.rectTransform.offsetMax = new Vector2(-24f, -24f);
        finished.preserveAspect = true;
        finished.raycastTarget = false;
        Place(Components<Text>(scene).Single(text => text.name == "DetailText").rectTransform, panel,
            new Vector2(.5f, .30f), new Vector2(720f, 100f));
        Place(Components<Text>(scene).Single(text => text.name == "QualityText").rectTransform, panel,
            new Vector2(.5f, .22f), new Vector2(660f, 56f));
        Place(Components<Text>(scene).Single(text => text.name == "ValueText").rectTransform, panel,
            new Vector2(.5f, .17f), new Vector2(660f, 56f));
    }

    private static void AddInitialCarvingPaths()
    {
        var library = CarvingPathLibrary.Load();
        if (library == null) throw new InvalidOperationException("CarvingPathLibrary missing.");
        var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>("Assets/GameContent/Config/ArtSpriteCatalog.asset");
        var entries = library.Entries.ToList();
        foreach (var definition in InitialGuides())
        {
            var rawId = "raw-stone.material.duan." + definition.Shape;
            var designId = "design." + definition.Design;
            var existingEntry = entries.FindIndex(entry => entry.rawStoneContentId == rawId && entry.designId == designId && entry.transitionSequence == 0);
            if (!catalog.TryGetExact(ArtAssetKey.Draft(rawId, designId, DraftSpriteRole.Main), out var draft))
                throw new InvalidOperationException("Missing draft: " + designId);
            var assetPath = PathRoot + definition.Design + "_draft_transition_000.asset";
            var path = AssetDatabase.LoadAssetAtPath<CarvingPathAsset>(assetPath);
            if (path == null)
            {
                path = ScriptableObject.CreateInstance<CarvingPathAsset>();
                AssetDatabase.CreateAsset(path, assetPath);
            }
            if (path.Version < 4 || !path.HasUsableStrokes())
            {
                path.ReplaceImportedContent(4, new[] { new CarvingStroke { id = definition.Design + "_draft_inkpool", closed = true, points = SmoothClosed(definition.Points) } });
                path.ConfigureIdentity(rawId, designId, 0);
                EditorUtility.SetDirty(path);
            }
            var entry = new CarvingPathLibraryEntry
            {
                rawStoneContentId = rawId, designId = designId, transitionSequence = 0,
                transitionPath = path, stepSprite = draft, path = path
            };
            if (existingEntry >= 0) entries[existingEntry] = entry;
            else entries.Add(entry);
        }
        library.ReplaceEntries(entries.ToArray());
        EditorUtility.SetDirty(library);
    }

    // Draft chalk ink-pool contours, sampled in the original full image canvas.
    private static IEnumerable<InitialGuide> InitialGuides()
    {
        yield return Guide("rectangle", "plain-rectangle", .312f,.594f, .325f,.633f, .43f,.609f, .547f,.582f, .609f,.559f, .656f,.516f, .758f,.484f, .82f,.422f, .836f,.32f, .812f,.218f, .766f,.188f, .641f,.181f, .508f,.203f, .422f,.234f, .312f,.234f, .219f,.254f, .168f,.305f, .14f,.375f, .148f,.469f, .188f,.539f, .25f,.57f);
        yield return Guide("rectangle", "cloud-rectangle", .15f,.35f, .147f,.44f, .18f,.53f, .25f,.60f, .36f,.635f, .47f,.636f, .59f,.614f, .70f,.594f, .77f,.555f, .82f,.48f, .835f,.38f, .81f,.29f, .74f,.235f, .64f,.21f, .49f,.202f, .34f,.211f, .23f,.249f, .175f,.30f);
        yield return Guide("rectangle", "crane-rectangle", .195f,.39f, .20f,.47f, .25f,.55f, .35f,.61f, .40f,.68f, .49f,.714f, .62f,.722f, .73f,.698f, .775f,.64f, .79f,.57f, .834f,.48f, .85f,.37f, .82f,.28f, .75f,.22f, .64f,.189f, .50f,.185f, .36f,.201f, .25f,.24f, .204f,.30f);
        yield return Guide("rectangle", "landscape-rectangle", .19f,.34f, .18f,.45f, .20f,.55f, .27f,.61f, .38f,.595f, .50f,.581f, .61f,.591f, .72f,.63f, .78f,.58f, .81f,.48f, .81f,.37f, .77f,.27f, .67f,.235f, .51f,.225f, .36f,.237f, .25f,.27f);
        yield return Guide("rectangle", "bamboo-rectangle", .25f,.33f, .233f,.46f, .244f,.59f, .28f,.66f, .38f,.706f, .53f,.729f, .67f,.719f, .76f,.68f, .805f,.60f, .82f,.48f, .815f,.36f, .77f,.26f, .68f,.216f, .53f,.207f, .38f,.224f, .29f,.265f);
        yield return Guide("bar", "ancient-jade-bar", .19f,.35f, .18f,.46f, .205f,.55f, .28f,.612f, .39f,.598f, .51f,.582f, .62f,.596f, .73f,.628f, .785f,.57f, .812f,.47f, .807f,.36f, .762f,.266f, .66f,.233f, .50f,.225f, .35f,.239f, .247f,.28f);
        yield return Guide("bar", "mist-valley-bar", .24f,.12f, .19f,.25f, .20f,.49f, .23f,.66f, .32f,.70f, .48f,.69f, .63f,.72f, .76f,.68f, .81f,.50f, .80f,.26f, .75f,.13f, .60f,.09f, .39f,.09f);
        yield return Guide("bar", "mystic-qilin-bar", .20f,.15f, .16f,.29f, .19f,.49f, .14f,.64f, .23f,.72f, .36f,.74f, .53f,.73f, .68f,.77f, .78f,.71f, .80f,.57f, .85f,.38f, .85f,.19f, .77f,.09f, .59f,.06f, .44f,.09f, .34f,.14f);
        yield return Guide("bar", "plum-bar", .24f,.12f, .17f,.29f, .17f,.42f, .25f,.51f, .39f,.55f, .55f,.55f, .70f,.51f, .78f,.44f, .83f,.39f, .84f,.24f, .78f,.12f, .63f,.06f, .40f,.05f);
        yield return Guide("bar", "plain-heart-bar", .26f,.12f, .20f,.24f, .20f,.51f, .22f,.68f, .32f,.72f, .45f,.70f, .58f,.72f, .73f,.70f, .79f,.64f, .80f,.40f, .78f,.20f, .69f,.11f, .47f,.09f);
    }

    private static Vector2[] SmoothClosed(Vector2[] anchors)
    {
        var points = new List<Vector2>();
        for (var index = 0; index < anchors.Length; index++)
        {
            var a = anchors[(index + anchors.Length - 1) % anchors.Length];
            var b = anchors[index];
            var c = anchors[(index + 1) % anchors.Length];
            var d = anchors[(index + 2) % anchors.Length];
            for (var sample = 0; sample < 6; sample++)
            {
                var t = sample / 6f;
                var point = .5f * (2f * b + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t * t +
                    (-a + 3f * b - 3f * c + d) * t * t * t);
                points.Add(new Vector2(Mathf.Clamp01(point.x), Mathf.Clamp01(point.y)));
            }
        }
        return points.ToArray();
    }

    private static InitialGuide Guide(string shape, string design, params float[] xy)
    {
        var points = new Vector2[xy.Length / 2];
        for (var index = 0; index < points.Length; index++) points[index] = new Vector2(xy[index * 2], xy[index * 2 + 1]);
        return new InitialGuide { Shape = shape, Design = design, Points = points };
    }

    private sealed class InitialGuide { public string Shape; public string Design; public Vector2[] Points; }

    private static IEnumerable<T> Components<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static RectTransform EnsureRect(Transform parent, string name)
    {
        var existing = parent.Find(name) as RectTransform;
        if (existing != null) return existing;
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Reference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(propertyName);
        if (property == null) throw new InvalidOperationException(target.name + ": missing property " + propertyName);
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Area(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 size, Vector2 offset = default)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
    }
}
