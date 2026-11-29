#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InkStone.SceneModules.PolishingWaxing.Editor
{
    public static class SequentialScratchSceneAssetBuilder
    {
        public const string PolishingScenePath = "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity";
        public const string WaxingScenePath = "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity";

        private const string ArtRoot = "Assets/SceneModules/PolishingWaxing/Art/Resources/PolishingWaxingUI";
        private const string StoneRoot = ArtRoot + "/Stones/SquareInkstone";
        private const string CraftArtRoot = "Assets/SceneModules";
        private const string SharedArtRoot = "Assets/SceneModules/CraftPresentation/Art/UIv04";
        private const string SharedToolArtRoot = "Assets/SceneModules/CraftPresentation/Art/Tools";
        private const string BuildRequestPath = "Library/BuildSequentialScratchScenes.request";

        [InitializeOnLoadMethod]
        private static void BuildWhenRequested()
        {
            if (!File.Exists(BuildRequestPath)) return;
            File.Delete(BuildRequestPath);
            EditorApplication.delayCall += Build;
        }

        [MenuItem("InkStone/Repair Sequential Polishing & Waxing Scenes")]
        public static void Build()
        {
            if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(PolishingScenePath) &&
                InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(WaxingScenePath)) return;
            ConfigureFrameSpriteImporter(SharedArtRoot + "/progress_arrow_horizontal.png");
            ConfigureFrameSpriteImporter(SharedArtRoot + "/progress_brush_vertical.png");
            ConfigureFrameSpriteImporter(SharedArtRoot + "/progress_brush_fill.png");
            ConfigureFrameSpriteImporter(SharedArtRoot + "/button_return.png");
            ConfigureToolSpriteImporter(SharedToolArtRoot + "/polishing_stone.png");
            ConfigureToolSpriteImporter(SharedToolArtRoot + "/wax_cloth.png");
            BuildScene(SequentialScratchSceneRoot.CraftMode.Polishing, PolishingScenePath);
            BuildScene(SequentialScratchSceneRoot.CraftMode.Waxing, WaxingScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Sequential polishing and waxing scenes repaired.");
        }

        public static void BuildFromCommandLine()
        {
            Build();
        }

        private static void BuildScene(SequentialScratchSceneRoot.CraftMode mode, string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rootObject = new GameObject(mode + "SceneRoot");
            var root = rootObject.AddComponent<SequentialScratchSceneRoot>();

            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.planeDistance = 1f;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = .5f;

            var background = CreateImage(canvasObject.transform, "Background", Stretch(), LoadSprite(
                mode == SequentialScratchSceneRoot.CraftMode.Polishing
                    ? CraftArtRoot + "/PolishingWaxing/Art/UIv04/polishing_background.png"
                    : CraftArtRoot + "/PolishingWaxing/Art/UIv04/waxing_background.png"));
            background.preserveAspect = false;
            background.raycastTarget = false;

            var safeArea = CreateRect(canvasObject.transform, "SafeArea", Stretch());
            safeArea.gameObject.AddComponent<SafeAreaRect>();

            var title = CreateText(safeArea, "ProcessTitle", mode == SequentialScratchSceneRoot.CraftMode.Polishing ? "打磨" : "上蜡",
                new Layout(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -110f), new Vector2(480f, 100f)), 54, FontStyle.Bold);
            title.color = new Color(.95f, .87f, .68f, 1f);

            var returnButton = CreateButton(safeArea, "ReturnButton", "返回",
                new Layout(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -105f), new Vector2(150f, 76f)));

            var isPolishing = mode == SequentialScratchSceneRoot.CraftMode.Polishing;
            var infoPanel = CreateImage(safeArea, "ProgressPanel",
                isPolishing
                    ? new Layout(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -250f), new Vector2(880f, 180f))
                    : new Layout(new Vector2(.91f, .5f), new Vector2(.91f, .5f), new Vector2(0f, 40f), new Vector2(620f, 64f)),
                LoadSprite(isPolishing
                    ? SharedArtRoot + "/progress_arrow_horizontal.png"
                    : SharedArtRoot + "/progress_brush_vertical.png"));
            infoPanel.type = Image.Type.Simple;
            infoPanel.preserveAspect = isPolishing;
            infoPanel.color = new Color(1f, 1f, 1f, .98f);
            if (!isPolishing) infoPanel.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);

            var stageLabel = CreateText(safeArea, "StageLabel", "第 1 / 3 层",
                isPolishing
                    ? new Layout(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(-165f, -170f), new Vector2(420f, 54f))
                    : new Layout(new Vector2(.78f, .9f), new Vector2(.78f, .9f), Vector2.zero, new Vector2(360f, 54f)), 28, FontStyle.Bold);
            stageLabel.alignment = TextAnchor.MiddleCenter;
            var progressLabel = CreateText(safeArea, "ProgressLabel", "0%",
                isPolishing
                    ? new Layout(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(255f, -170f), new Vector2(240f, 54f))
                    : new Layout(new Vector2(.78f, .14f), new Vector2(.78f, .14f), Vector2.zero, new Vector2(360f, 54f)), 28, FontStyle.Bold);
            progressLabel.alignment = TextAnchor.MiddleCenter;

            var progressTrack = CreateImage(safeArea, "ProgressTrack",
                isPolishing
                    ? new Layout(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -250f), new Vector2(720f, 66f))
                    : new Layout(new Vector2(.91f, .5f), new Vector2(.91f, .5f), new Vector2(0f, 40f), new Vector2(620f, 64f)),
                LoadSprite(isPolishing
                    ? SharedArtRoot + "/progress_arrow_horizontal.png"
                    : SharedArtRoot + "/progress_brush_vertical.png"));
            progressTrack.preserveAspect = false;
            progressTrack.color = new Color(1f, 1f, 1f, .7f);
            if (!isPolishing) progressTrack.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
            var progressFill = CreateImage(
                progressTrack.transform,
                "ProgressFill",
                Stretch(),
                LoadSprite(isPolishing
                    ? SharedArtRoot + "/progress_arrow_horizontal_alt.png"
                    : SharedArtRoot + "/progress_brush_fill.png"));
            progressFill.rectTransform.offsetMin = isPolishing ? new Vector2(18f, 13f) : new Vector2(44f, 14f);
            progressFill.rectTransform.offsetMax = isPolishing ? new Vector2(-18f, -13f) : new Vector2(-44f, -14f);
            progressFill.type = Image.Type.Filled;
            // The brush art is authored horizontally. Rotate the whole rail for waxing, then fill
            // left-to-right in local space so progress grows from the bottom in screen space.
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.fillAmount = 0f;
            progressFill.color = Color.white;
            progressFill.raycastTarget = false;

            var layerIndicators = new Image[3];
            for (var index = 0; index < layerIndicators.Length; index++)
            {
                layerIndicators[index] = CreateImage(safeArea, $"LayerIndicator_{index + 1}",
                    isPolishing
                        ? new Layout(new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(-32f + index * 32f, -320f), new Vector2(22f, 22f))
                        : new Layout(new Vector2(.91f, .5f), new Vector2(.91f, .5f), new Vector2(0f, -245f + index * 34f), new Vector2(22f, 22f)), null);
                layerIndicators[index].color = index == 0
                    ? new Color(.92f, .84f, .58f, 1f)
                    : new Color(.24f, .22f, .18f, .62f);
                layerIndicators[index].raycastTarget = false;
            }

            // 端砚直接位于工坊背景上，保留透明输入面，不再使用白色衬底或大框。
            // Waxing reserves the right edge for its vertical brush progress control. Polishing has a
            // horizontal progress control, so its work surface remains centered in the available view.
            var workSurfaceAnchor = isPolishing ? .5f : .45f;
            var scratchSurface = CreateRect(safeArea, "ScratchSurface",
                new Layout(new Vector2(workSurfaceAnchor, .5f), new Vector2(workSurfaceAnchor, .5f), new Vector2(0f, 15f), new Vector2(960f, 760f)));
            var inputGraphic = scratchSurface.gameObject.AddComponent<Image>();
            inputGraphic.color = new Color(1f, 1f, 1f, .001f);
            inputGraphic.raycastTarget = true;

            // 只保存一个端砚 Image。运行时在同一张纹理内把当前状态替换为下一状态，
            // 避免完整端砚叠图造成双影，以及最后一层淡出后出现空白。
            var stoneImage = CreateImage(scratchSurface, "StoneImage", Stretch(), LoadSprite(StoneRoot + "/Completed.png"));
            stoneImage.preserveAspect = false;
            stoneImage.raycastTarget = false;

            var flash = CreateImage(scratchSurface, "LayerCompleteFlash", Stretch(), null);
            flash.color = new Color(.96f, .78f, .38f, 0f);
            flash.raycastTarget = false;

            var toolSpritePath = mode == SequentialScratchSceneRoot.CraftMode.Polishing
                ? SharedToolArtRoot + "/polishing_stone.png"
                : SharedToolArtRoot + "/wax_cloth.png";
            var tool = CreateImage(scratchSurface, "FollowingTool",
                new Layout(new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(150f, 150f)),
                LoadSprite(toolSpritePath));
            tool.preserveAspect = true;
            tool.raycastTarget = false;

            var scratchParticles = CreateParticles(scratchSurface, "ScratchParticles", false,
                mode == SequentialScratchSceneRoot.CraftMode.Polishing
                    ? new Color(.72f, .76f, .72f, .75f)
                    : new Color(.92f, .76f, .40f, .78f));
            var completeParticles = CreateParticles(scratchSurface, "LayerCompleteParticles", true, new Color(.96f, .76f, .28f, .9f));

            var instruction = CreateText(safeArea, "InstructionLabel",
                mode == SequentialScratchSceneRoot.CraftMode.Polishing ? "滑动磨具，刮除当前打磨层" : "滑动蜡具，刮除当前蜡层",
                new Layout(new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 170f), new Vector2(840f, 78f)), 32, FontStyle.Bold);
            instruction.color = new Color(.96f, .90f, .78f, 1f);

            var serializedRoot = new SerializedObject(root);
            serializedRoot.FindProperty("mode").enumValueIndex = (int)mode;
            serializedRoot.FindProperty("completionRatio").floatValue = .95f;
            serializedRoot.FindProperty("transitionDelay").floatValue = .35f;
            serializedRoot.FindProperty("scratchSurface").objectReferenceValue = scratchSurface;
            serializedRoot.FindProperty("stoneImage").objectReferenceValue = stoneImage;
            serializedRoot.FindProperty("artCatalog").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/GameContent/Config/ArtSpriteCatalog.asset");
            serializedRoot.FindProperty("toolImage").objectReferenceValue = tool;
            serializedRoot.FindProperty("progressFill").objectReferenceValue = progressFill;
            serializedRoot.FindProperty("progressFillMethod").enumValueIndex = (int)progressFill.fillMethod;
            serializedRoot.FindProperty("progressFillOrigin").intValue = progressFill.fillOrigin;
            var indicatorProperty = serializedRoot.FindProperty("layerIndicators");
            indicatorProperty.arraySize = layerIndicators.Length;
            for (var index = 0; index < layerIndicators.Length; index++)
                indicatorProperty.GetArrayElementAtIndex(index).objectReferenceValue = layerIndicators[index];
            serializedRoot.FindProperty("stageLabel").objectReferenceValue = stageLabel;
            serializedRoot.FindProperty("progressLabel").objectReferenceValue = progressLabel;
            serializedRoot.FindProperty("instructionLabel").objectReferenceValue = instruction;
            serializedRoot.FindProperty("returnButton").objectReferenceValue = returnButton;
            serializedRoot.FindProperty("layerCompleteFlash").objectReferenceValue = flash;
            serializedRoot.FindProperty("scratchParticles").objectReferenceValue = scratchParticles;
            serializedRoot.FindProperty("layerCompleteParticles").objectReferenceValue = completeParticles;
            serializedRoot.ApplyModifiedPropertiesWithoutUndo();

            scratchSurface.gameObject.AddComponent<ScratchSurfaceEventForwarder>().Bind(root);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var sceneCamera = SceneModuleViewport.EnsureCamera(scene);
            sceneCamera.cullingMask |= 1 << canvasObject.layer;
            canvas.worldCamera = sceneCamera;
            InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene, mode.ToString());
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void GenerateWaxingLayerAssets()
        {
            Directory.CreateDirectory(StoneRoot);
            var sourcePath = StoneRoot + "/Completed.png";
            var source = LoadPngTexture(sourcePath);
            if (source == null) throw new InvalidOperationException("Completed inkstone texture is missing.");

            WriteWaxingLayer(source, StoneRoot + "/WaxingLayer1Thick.png", 0);
            WriteWaxingLayer(source, StoneRoot + "/WaxingLayer2Medium.png", 1);
            WriteWaxingLayer(source, StoneRoot + "/WaxingLayer3Thin.png", 2);
            AssetDatabase.Refresh();
            ConfigureSpriteImporter(StoneRoot + "/WaxingLayer1Thick.png");
            ConfigureSpriteImporter(StoneRoot + "/WaxingLayer2Medium.png");
            ConfigureSpriteImporter(StoneRoot + "/WaxingLayer3Thin.png");
            UnityEngine.Object.DestroyImmediate(source);
        }

        private static Texture2D LoadPngTexture(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            return ImageConversion.LoadImage(texture, File.ReadAllBytes(assetPath), false) ? texture : null;
        }

        private static void WriteWaxingLayer(Texture2D source, string outputPath, int variant)
        {
            var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false);
            var sourcePixels = source.GetPixels32();
            var output = new Color32[sourcePixels.Length];
            var strength = variant == 0 ? .46f : variant == 1 ? .28f : .14f;

            for (var y = 0; y < source.height; y++)
            for (var x = 0; x < source.width; x++)
            {
                var index = y * source.width + x;
                var original = sourcePixels[index];
                if (original.a <= 8)
                {
                    output[index] = original;
                    continue;
                }

                var u = x / (float)Mathf.Max(1, source.width - 1);
                var v = y / (float)Mathf.Max(1, source.height - 1);
                var broad = Mathf.Sin((u * (11f + variant * 3f) + v * (7f - variant)) * Mathf.PI);
                var swirlX = u - (.42f + variant * .08f);
                var swirlY = v - (.54f - variant * .05f);
                var radius = Mathf.Sqrt(swirlX * swirlX + swirlY * swirlY);
                var swirl = Mathf.Sin((radius * (44f + variant * 9f) + u * (3.1f + variant) + v * 2.3f) * Mathf.PI);
                var grain = Mathf.PerlinNoise(u * (18f + variant * 5f) + variant * 11.3f, v * (15f + variant * 4f) + 7.1f);
                var waxPattern = Mathf.Clamp01(.50f + broad * .18f + swirl * .16f + (grain - .5f) * .55f);
                var waxColor = variant == 0
                    ? new Color(.82f, .80f, .71f, 1f)
                    : variant == 1
                        ? new Color(.76f, .74f, .65f, 1f)
                        : new Color(.70f, .70f, .65f, 1f);
                var originalColor = (Color)original;
                var coated = Color.Lerp(originalColor, waxColor, strength * (.58f + waxPattern * .42f));
                var highlight = Mathf.Pow(Mathf.Clamp01(swirl * .5f + .5f), 5f) * strength * .22f;
                coated += new Color(highlight, highlight, highlight * .82f, 0f);
                coated.a = originalColor.a;
                output[index] = coated;
            }

            result.SetPixels32(output);
            result.Apply(false, false);
            File.WriteAllBytes(outputPath, result.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(result);
        }

        private static void ConfigureSpriteImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static void ConfigureFrameSpriteImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spriteBorder = new Vector4(140f, 70f, 140f, 70f);
            importer.SaveAndReimport();
        }

        private static void ConfigureToolSpriteImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing generated process tool art: " + path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static ParticleSystem CreateParticles(Transform parent, string name, bool burst, Color color)
        {
            var particlesObject = new GameObject(name, typeof(RectTransform), typeof(ParticleSystem));
            particlesObject.transform.SetParent(parent, false);
            var particles = particlesObject.GetComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = burst ? .55f : .28f;
            main.startSpeed = burst ? 120f : 35f;
            main.startSize = burst ? 16f : 9f;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = burst ? 80 : 48;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = burst ? 120f : 20f;
            return particles;
        }

        private static RectTransform CreateRect(Transform parent, string name, Layout layout)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            var rect = gameObject.GetComponent<RectTransform>();
            ApplyLayout(rect, layout);
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Layout layout, Sprite sprite)
        {
            var rect = CreateRect(parent, name, layout);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, Layout layout, int fontSize, FontStyle style)
        {
            var rect = CreateRect(parent, name, layout);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, fontSize);
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = new Color(.16f, .14f, .11f, 1f);
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Layout layout)
        {
            var image = CreateImage(parent, name, layout, LoadSprite(SharedArtRoot + "/button_return.png"));
            image.preserveAspect = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var labelText = CreateText(image.transform, "Label", label, Stretch(), 24, FontStyle.Bold);
            labelText.color = new Color(.96f, .90f, .74f, 1f);
            return button;
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Layout Stretch()
        {
            return new Layout(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
        }

        private static void ApplyLayout(RectTransform rect, Layout layout)
        {
            rect.anchorMin = layout.AnchorMin;
            rect.anchorMax = layout.AnchorMax;
            rect.pivot = new Vector2(.5f, .5f);
            if (layout.Stretch)
            {
                rect.offsetMin = layout.Position;
                rect.offsetMax = layout.Size;
                return;
            }
            rect.anchoredPosition = layout.Position;
            rect.sizeDelta = layout.Size;
        }

        private static void EnsureBuildSettings()
        {
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PolishingScenePath,
                WaxingScenePath
            };
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                scenes.Add(paths.Contains(scene.path)
                    ? new EditorBuildSettingsScene(scene.path, true)
                    : scene);
                paths.Remove(scene.path);
            }
            foreach (var path in paths) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private readonly struct Layout
        {
            public Layout(Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, bool stretch = false)
            {
                AnchorMin = anchorMin;
                AnchorMax = anchorMax;
                Position = position;
                Size = size;
                Stretch = stretch;
            }

            public Vector2 AnchorMin { get; }
            public Vector2 AnchorMax { get; }
            public Vector2 Position { get; }
            public Vector2 Size { get; }
            public bool Stretch { get; }
        }
    }

}
#endif
