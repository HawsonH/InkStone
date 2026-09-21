using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Carving.Contracts;

namespace InkStone.SceneModules.Carving
{
    /// <summary>雕刻场景的正式根节点；保留描线交互，只通过 CarvingResult 离开场景。</summary>
    public sealed class CarvingSceneRoot : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler,
        ISceneModule<CarvingRequest, CarvingResult>
    {
        public const float DetectionSpacing = 5f;
        public const float AllowedError = 20f;
        public const float MaximumRawScore = 40f;
        // Pointer sampling leaves tiny gaps even when the player has visibly traced a full curve.
        // Requiring every sample made the first stage appear stuck at 50%.
        private const float CompletionRatio = .95f;

        [Serializable]
        private sealed class LocalDemoData
        {
            public string StoneId = "stone_first_demo";
            public string StoneDisplayName = "端砚原石";
            public string StoneGrade = "一级";
            public string DraftId = "draft_classic_rectangle_001";
            public string DraftDisplayName = "经典矩形端砚";
        }

        [Header("Portrait header")]
        [SerializeField] private Text stoneNameText;
        [SerializeField] private Text stoneGradeText;
        [SerializeField] private Text draftNameText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;

        [Header("Carving surface")]
        [SerializeField] private RectTransform drawingArea;
        [SerializeField] private RectTransform stoneViewport;
        [SerializeField] private Image drawingAreaBackground;
        [SerializeField] private Image originalStoneImage;
        [SerializeField] private Image stageOneStoneImage;
        [SerializeField] private Image completedStoneImage;
        [SerializeField] private RectTransform standardCurveOutline;
        [SerializeField] private RectTransform standardCurveMain;
        [SerializeField] private RectTransform playerTrace;
        [SerializeField] private Text stageHintText;

        [Header("Tools and actions")]
        [SerializeField] private Button tool1Button;
        [SerializeField] private Button tool2Button;
        [SerializeField] private Image tool1Image;
        [SerializeField] private Image tool2Image;
        [SerializeField] private Button returnButton;
        [SerializeField] private Button storeButton;

        [Header("Feedback")]
        [SerializeField] private CanvasGroup feedbackPanel;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private readonly LocalDemoData demo = new LocalDemoData();
        private readonly TaskCompletionSource<CarvingResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private CarvingRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private readonly List<Vector2>[] standardPoints = { new List<Vector2>(), new List<Vector2>() };
        private readonly List<float>[] minimumDistances = { new List<float>(), new List<float>() };
        private readonly bool[] stageLocked = new bool[2];
        private readonly float[] lockedRateSums = new float[2];
        private int stage;
        private int selectedTool;
        private bool pointerActive;
        private Vector2 previousPointer;
        private float targetProgress;
        private float shownProgress;
        private float carveRawScore;
        private int lastAppliedGuideStage = -1;
        private Coroutine feedbackRoutine;
        private Coroutine stoneRoutine;
        private Font runtimeChineseFont;
        private bool storeDetailsAcknowledged;
        private Sprite runtimeCircleSprite;
        private Texture2D runtimeCircleTexture;
        private readonly List<Sprite> runtimeArtSprites = new List<Sprite>();
        private RectTransform playerTraceOutline;
        private RectTransform playerTraceMain;
        private readonly RectTransform[] standardOutlineStages = new RectTransform[2];
        private readonly RectTransform[] standardMainStages = new RectTransform[2];
        private readonly List<Image> playerOutlinePool = new List<Image>();
        private readonly List<Image> playerMainPool = new List<Image>();
        private int activePlayerOutlineImages;
        private int activePlayerMainImages;

        private const float StandardCurveWidth = 14f;
        private const float StandardOutlineWidth = 22f;
        public const float CurveSafetyMargin = 25f;
        private const int VisualCurveSampleStep = 3;
        private const float PlayerTraceWidth = 12f;
        private const float PlayerOutlineWidth = 19f;
        private static readonly Color GuideOutline = new Color(.018f, .035f, .03f, 1f);
        private static readonly Color GuideMain = new Color(1f, .84f, .40f, 1f);
        private static readonly Color ToolOneTrace = new Color(.98f, .20f, .09f, 1f);
        private static readonly Color ToolTwoTrace = new Color(1f, .67f, .12f, 1f);
        private static readonly Color TraceOutline = new Color(.10f, .015f, .01f, 1f);

        public int CurrentStage => stage;
        public int SelectedTool => selectedTool;
        public float Progress => targetProgress;
        public float CarveRawScore => carveRawScore;
        public bool IsStoreEnabled => storeButton != null && storeButton.interactable;
        public bool IsFeedbackVisible => feedbackPanel != null && feedbackPanel.gameObject.activeSelf;
        public string FeedbackMessage => feedbackText == null ? string.Empty : feedbackText.text;
        public int StageOnePointCount => standardPoints[0].Count;
        public int StageTwoPointCount => standardPoints[1].Count;
        public Image DrawingAreaBackground => drawingAreaBackground;
        public RectTransform StoneViewport => stoneViewport;
        public Image OriginalStoneImage => originalStoneImage;
        public Image StageOneStoneImage => stageOneStoneImage;
        public Image CompletedStoneImage => completedStoneImage;
        public RectTransform StandardCurveOutline => standardCurveOutline;
        public RectTransform StandardCurveMain => standardCurveMain;
        public RectTransform PlayerTrace => playerTrace;
        public int StandardOutlineImageCount => standardCurveOutline.GetComponentsInChildren<Image>(false).Length;
        public int StandardMainImageCount => standardCurveMain.GetComponentsInChildren<Image>(false).Length;
        public int PlayerTraceImageCount => activePlayerOutlineImages + activePlayerMainImages;
        public SceneId Id => CarvingSceneId.Value;
        public Task<CarvingResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
            {
                throw new ArgumentException($"Expected scene id '{Id}', but received '{context.SceneId}'.", nameof(sceneContext));
            }
        }

        public void Initialize(SceneModuleContext sceneContext, CarvingRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext))
            {
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            }

            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
            demo.StoneId = request.SourceStone.StoneId;
            demo.StoneDisplayName = request.SourceStone.DisplayName;
            demo.StoneGrade = request.SourceStone.GradeDisplayName;
            demo.DraftId = request.DesignId;
            demo.DraftDisplayName = request.DesignDisplayName;
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null)
            {
                throw new InvalidOperationException("Carving must receive a request before it starts.");
            }

            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(CarvingResult.Cancelled()));
        }

        public bool StandardPointsAreInsideViewport(float margin)
        {
            var bounds = stoneViewport.rect;
            bounds.xMin += margin;
            bounds.xMax -= margin;
            bounds.yMin += margin;
            bounds.yMax -= margin;
            foreach (var stagePoints in standardPoints)
                foreach (var point in stagePoints)
                    if (!bounds.Contains(point)) return false;
            return true;
        }

        private static readonly Color ToolIdle = new Color(0.12f, 0.27f, 0.25f, 1f);
        private static readonly Color ToolSelected = new Color(0.69f, 0.16f, 0.12f, 1f);
        private static readonly Color ToolLocked = new Color(0.20f, 0.22f, 0.21f, 0.72f);

        private IEnumerator Start()
        {
            // Game View fixed-resolution changes settle after the first UI layout pass.
            // Build all viewport-local points only after StoneViewport has its final rect.
            yield return null;
            Canvas.ForceUpdateCanvases();
            Initialize();
        }

        private void OnDestroy()
        {
            Dispose();
            if (runtimeChineseFont != null)
            {
                Destroy(runtimeChineseFont);
            }
            if (runtimeCircleSprite != null) Destroy(runtimeCircleSprite);
            if (runtimeCircleTexture != null) Destroy(runtimeCircleTexture);
            foreach (var sprite in runtimeArtSprites)
            {
                if (sprite != null) Destroy(sprite);
            }
        }

        private void Update()
        {
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, 90f * Time.unscaledDeltaTime);
            ApplyProgressVisual(shownProgress);
            ApplyGuideLayerVisibility(stage);
        }

        private void Initialize()
        {
            ReplaceFontsForChineseText();
            stoneNameText.text = demo.StoneDisplayName;
            stoneGradeText.text = $"品级：{demo.StoneGrade}";
            draftNameText.text = $"设计稿：{demo.DraftDisplayName}";

            tool1Button.onClick.RemoveAllListeners();
            tool2Button.onClick.RemoveAllListeners();
            returnButton.onClick.RemoveAllListeners();
            storeButton.onClick.RemoveAllListeners();
            feedbackCloseButton.onClick.RemoveAllListeners();
            tool1Button.onClick.AddListener(() => SelectTool(1));
            tool2Button.onClick.AddListener(() => SelectTool(2));
            returnButton.onClick.AddListener(OnReturn);
            storeButton.onClick.AddListener(OnStore);
            feedbackCloseButton.onClick.AddListener(HideFeedback);

            stage = 0;
            selectedTool = 0;
            targetProgress = shownProgress = carveRawScore = 0f;
            stageLocked[0] = stageLocked[1] = false;
            lockedRateSums[0] = lockedRateSums[1] = 0f;
            feedbackPanel.gameObject.SetActive(false);
            RebuildStandardPoints();
            ConfigureImageVisuals();
            ApplyCarvingArtwork();
            DisableLegacySolidBackgrounds();
            UpdateUiState();
            ApplyProgressVisual(0f);
        }

        /// <summary>
        /// Older play-mode backup scenes keep the original opaque teal Images even after the
        /// on-disk scene has been updated.  Disable their Image components explicitly instead
        /// of merely changing alpha: this keeps every child label/frame alive while ensuring
        /// no solid colour panel can render over the workshop background.
        /// </summary>
        private void DisableLegacySolidBackgrounds()
        {
            var canvasRoot = GetUiRoot().root;
            foreach (var image in FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                if (image == null || image.transform.root != canvasRoot) continue;
                if (image.name != "TopInkWash" && image.name != "Header") continue;

                image.enabled = false;
                image.raycastTarget = false;
            }
        }

        private void ApplyCarvingArtwork()
        {
            ApplyImageArtwork("InkBackground", "CarvingUI/CarvingBackground", false, false);
            SetImageAlpha("Header", 0f);
            SetImageAlpha("ToolArea", 0f);
            SetImageAlpha("ActionArea", 0f);
            SetImageAlpha("GoldTopRule", 0f);
            SetImageAlpha("BottomInkWash", 0f);

            ApplyArtworkToObject("StoneName", "CarvingUI/Buttons/ZiduanTitle", true, false);
            SetAnchors("StoneName", new Vector2(.055f, .49f), new Vector2(.48f, .80f));

            ApplyImageArtwork("ProgressBack", "CarvingUI/Frames/ProgressFrame", false, true);
            SetAnchors("ProgressBack", new Vector2(.055f, .08f), new Vector2(.945f, .37f));
            ConfigureProgressFillArtwork();
            ConfigureProgressLabel();

            ApplyImageArtwork("CarvingFrame", "CarvingUI/Frames/MainFrame", false, true);
            SetImageAlpha("DrawingAreaBackground", 0f);
            ApplyStoneArtwork(originalStoneImage, "CarvingUI/Stones/SquareInkstone/RawStone");
            ApplyStoneArtwork(stageOneStoneImage, "CarvingUI/Stones/SquareInkstone/CarvingStage1");
            ApplyStoneArtwork(completedStoneImage, "CarvingUI/Stones/SquareInkstone/CarvingComplete");

            ApplyButtonArtwork(tool1Button, "CarvingUI/Buttons/CarvingKnife1");
            ApplyButtonArtwork(tool2Button, "CarvingUI/Buttons/CarvingKnife2");
            ApplyButtonArtwork(returnButton, "CarvingUI/Buttons/Return");
            ApplyButtonArtwork(storeButton, "CarvingUI/Buttons/Store");

            HideTextObjects("Title", "StoneGrade", "DraftName", "Score", "ToolTitle", "StageHint");
        }

        private void ApplyStoneArtwork(Image image, string resourcePath)
        {
            ApplySprite(image, resourcePath, true, false);
            if (image != null) image.raycastTarget = false;
        }

        private void ConfigureProgressFillArtwork()
        {
            if (progressFill == null) return;
            var fillRect = progressFill.rectTransform;
            // 让 Fill Amount 覆盖整段可用轨道。此前仅占 31% 宽度，50% 时看起来像未同步。
            fillRect.anchorMin = new Vector2(.08f, .30f);
            fillRect.anchorMax = new Vector2(.92f, .70f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.color = new Color(.86f, .64f, .25f, .95f);
        }

        private void ConfigureProgressLabel()
        {
            if (progressText == null) return;
            progressText.enabled = true;
            progressText.alignment = TextAnchor.MiddleCenter;
            progressText.fontStyle = FontStyle.Bold;
            progressText.color = new Color(.13f, .12f, .10f, 1f);
            SetAnchors("ProgressText", new Vector2(.055f, .08f), new Vector2(.945f, .37f));
        }

        private void ApplyImageArtwork(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            var target = FindObjectTransform(objectName);
            if (target == null) return;
            ApplySprite(target.GetComponent<Image>(), resourcePath, preserveAspect, sliced);
        }

        private void ApplyArtworkToObject(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            var target = FindObjectTransform(objectName);
            if (target == null) return;

            // Unity UI 禁止在同一节点同时挂 Text 与 Image。标题节点本身是 Text，
            // 因此必须在它下面建立专用美术节点，不能直接 AddComponent<Image>()。
            var image = target.GetComponent<Image>();
            if (image == null)
            {
                var artwork = target.Find("Artwork");
                if (artwork == null)
                {
                    var artworkObject = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
                    artworkObject.transform.SetParent(target, false);
                    artwork = artworkObject.transform;
                    var rect = artwork.GetComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    artwork.SetAsFirstSibling();
                }

                image = artwork.GetComponent<Image>() ?? artwork.gameObject.AddComponent<Image>();
            }

            image.raycastTarget = false;
            ApplySprite(image, resourcePath, preserveAspect, sliced);
            foreach (var text in target.GetComponents<Text>()) text.enabled = false;
        }

        private void ApplyButtonArtwork(Button button, string resourcePath)
        {
            if (button == null) return;
            ApplySprite(button.GetComponent<Image>(), resourcePath, true, false);
            foreach (var text in button.GetComponentsInChildren<Text>(true)) text.enabled = false;
        }

        private void ApplySprite(Image image, string resourcePath, bool preserveAspect, bool sliced)
        {
            if (image == null) return;
            var importedSprites = Resources.LoadAll<Sprite>(resourcePath);
            if (importedSprites.Length > 0 && importedSprites[0] != null)
            {
                image.sprite = importedSprites[0];
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                image.preserveAspect = preserveAspect;
                image.color = Color.white;
                return;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                Debug.LogWarning($"[Carving] Missing artwork at Resources/{resourcePath}.");
                return;
            }

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0u, SpriteMeshType.FullRect, GetFrameBorder(resourcePath));
            runtimeArtSprites.Add(sprite);
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = Color.white;
        }

        private static Vector4 GetFrameBorder(string resourcePath)
        {
            return resourcePath.Contains("MainFrame", StringComparison.Ordinal) ? new Vector4(110f, 110f, 110f, 110f) :
                resourcePath.Contains("ProgressFrame", StringComparison.Ordinal) ? new Vector4(90f, 90f, 90f, 90f) : Vector4.zero;
        }

        private void SetAnchors(string objectName, Vector2 anchorMin, Vector2 anchorMax)
        {
            var target = FindObjectTransform(objectName) as RectTransform;
            if (target == null) return;
            target.anchorMin = anchorMin;
            target.anchorMax = anchorMax;
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
        }

        private void SetImageAlpha(string objectName, float alpha)
        {
            var target = FindObjectTransform(objectName);
            var image = target == null ? null : target.GetComponent<Image>();
            if (image == null) return;
            var color = image.color;
            color.a = alpha;
            image.color = color;
        }

        private void HideTextObjects(params string[] objectNames)
        {
            foreach (var text in GetUiRoot().GetComponentsInChildren<Text>(true))
            {
                foreach (var objectName in objectNames)
                {
                    if (text.name != objectName) continue;
                    text.enabled = false;
                    break;
                }
            }
        }

        private Transform FindObjectTransform(string objectName)
        {
            foreach (var candidate in GetUiRoot().GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name == objectName) return candidate;
            }

            return null;
        }

        private Transform GetUiRoot()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null ? canvas.transform : transform.root;
        }

        private void ConfigureImageVisuals()
        {
            drawingAreaBackground.color = new Color(.025f, .055f, .05f, 1f);
            runtimeCircleSprite = CreateCircleSprite();
            ConfigureStoneImage(originalStoneImage, new Color(.13f, .24f, .22f, 1f));
            ConfigureStoneImage(stageOneStoneImage, new Color(.15f, .32f, .27f, 1f));
            ConfigureStoneImage(completedStoneImage, new Color(.19f, .42f, .33f, 1f));
            for (var curveStage = 0; curveStage < 2; curveStage++)
            {
                standardOutlineStages[curveStage] = CreateLayer(standardCurveOutline, $"Stage{curveStage + 1}");
                standardMainStages[curveStage] = CreateLayer(standardCurveMain, $"Stage{curveStage + 1}");
                var guideResource = curveStage == 0
                    ? "CarvingUI/Guides/SquareInkstoneOuterGuide"
                    : "CarvingUI/Guides/SquareInkstoneInnerGuide";
                if (!TryCreateStaticGuide(standardMainStages[curveStage], guideResource))
                {
                    // SVG 尚未导入或意外缺失时，保留原有的实时线段显示作为安全回退。
                    BuildCurveImages(standardOutlineStages[curveStage], standardPoints[curveStage], StandardOutlineWidth, GuideOutline);
                    BuildCurveImages(standardMainStages[curveStage], standardPoints[curveStage], StandardCurveWidth, GuideMain);
                }
            }
            playerTraceOutline = CreateLayer(playerTrace, "PlayerTraceOutline");
            playerTraceMain = CreateLayer(playerTrace, "PlayerTraceMain");
            SetVisualStage(0);
        }

        private Sprite CreateCircleSprite()
        {
            const int size = 32;
            runtimeCircleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "CarvingTraceRuntimeCircle",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * .5f;
            var radius = center - .5f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + 1f - distance) * 255f));
            }
            runtimeCircleTexture.SetPixels32(pixels);
            runtimeCircleTexture.Apply(false, true);
            return Sprite.Create(runtimeCircleTexture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), size);
        }

        private void ConfigureStoneImage(Image image, Color color)
        {
            image.sprite = runtimeCircleSprite;
            image.color = color;
            image.raycastTarget = false;
        }

        private static RectTransform CreateLayer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void BuildCurveImages(Transform parent, IReadOnlyList<Vector2> points, float width, Color color)
        {
            for (var i = 0; i < points.Count; i += VisualCurveSampleStep)
            {
                var next = (i + VisualCurveSampleStep) % points.Count;
                CreateLineImage(parent, $"Segment_{i:0000}", points[i], points[next], width, color);
                CreateDotImage(parent, $"Joint_{i:0000}", points[i], width, color);
            }
        }

        private Image CreateLineImage(Transform parent, string name, Vector2 from, Vector2 to, float width, Color color)
        {
            var image = CreateVisualImage(parent, name, null, color);
            PositionLine(image.rectTransform, from, to, width);
            return image;
        }

        private Image CreateDotImage(Transform parent, string name, Vector2 point, float diameter, Color color)
        {
            var image = CreateVisualImage(parent, name, runtimeCircleSprite, color);
            image.rectTransform.anchoredPosition = point;
            image.rectTransform.sizeDelta = Vector2.one * diameter;
            return image;
        }

        private static Image CreateVisualImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            return image;
        }

        private static bool TryCreateStaticGuide(Transform parent, string resourcePath)
        {
            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            var sprite = sprites.Length > 0 ? sprites[0] : null;
            if (sprite == null) return false;

            var image = CreateVisualImage(parent, "StaticVectorGuide", sprite, Color.white);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.preserveAspect = true;
            return true;
        }

        private static void PositionLine(RectTransform rect, Vector2 from, Vector2 to, float width)
        {
            var delta = to - from;
            rect.anchoredPosition = (from + to) * .5f;
            rect.sizeDelta = new Vector2(Mathf.Max(delta.magnitude, .01f), width);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private void RebuildStandardPoints()
        {
            Canvas.ForceUpdateCanvases();
            var rect = stoneViewport.rect;
            var halfWidth = Mathf.Max(1f, rect.width * .5f - CurveSafetyMargin);
            var halfHeight = Mathf.Max(1f, rect.height * .5f - CurveSafetyMargin);

            // The first pass follows the inner edge of the stone, never the larger DrawingArea.
            var outer = new[]
            {
                new Vector2(-halfWidth * .58f, halfHeight * .88f), new Vector2(halfWidth * .58f, halfHeight * .88f),
                new Vector2(halfWidth * .82f, halfHeight * .62f), new Vector2(halfWidth * .82f, -halfHeight * .62f),
                new Vector2(halfWidth * .58f, -halfHeight * .88f), new Vector2(-halfWidth * .58f, -halfHeight * .88f),
                new Vector2(-halfWidth * .82f, -halfHeight * .62f), new Vector2(-halfWidth * .82f, halfHeight * .62f)
            };

            // The second pass is a compact detail in the centre of the same viewport.
            var inner = new[]
            {
                new Vector2(0f, halfHeight * .43f), new Vector2(halfWidth * .32f, halfHeight * .29f),
                new Vector2(halfWidth * .38f, 0f), new Vector2(halfWidth * .20f, -halfHeight * .29f),
                new Vector2(0f, -halfHeight * .38f), new Vector2(-halfWidth * .24f, -halfHeight * .23f),
                new Vector2(-halfWidth * .36f, 0f), new Vector2(-halfWidth * .27f, halfHeight * .27f)
            };

            BuildClosedCurve(outer, standardPoints[0]);
            BuildClosedCurve(inner, standardPoints[1]);
            for (var s = 0; s < 2; s++)
            {
                minimumDistances[s].Clear();
                for (var i = 0; i < standardPoints[s].Count; i++)
                {
                    minimumDistances[s].Add(float.PositiveInfinity);
                }
            }
        }

        private static void BuildClosedCurve(IReadOnlyList<Vector2> controls, List<Vector2> output)
        {
            var dense = new List<Vector2>();
            for (var i = 0; i < controls.Count; i++)
            {
                var p0 = controls[(i - 1 + controls.Count) % controls.Count];
                var p1 = controls[i];
                var p2 = controls[(i + 1) % controls.Count];
                var p3 = controls[(i + 2) % controls.Count];
                for (var step = 0; step < 30; step++)
                {
                    dense.Add(CatmullRom(p0, p1, p2, p3, step / 30f));
                }
            }
            dense.Add(dense[0]);

            output.Clear();
            output.Add(dense[0]);
            var distanceSinceSample = 0f;
            var cursor = dense[0];
            for (var i = 1; i < dense.Count; i++)
            {
                var end = dense[i];
                var segment = Vector2.Distance(cursor, end);
                while (distanceSinceSample + segment >= DetectionSpacing)
                {
                    var needed = DetectionSpacing - distanceSinceSample;
                    cursor = Vector2.Lerp(cursor, end, needed / segment);
                    output.Add(cursor);
                    segment = Vector2.Distance(cursor, end);
                    distanceSinceSample = 0f;
                }
                distanceSinceSample += segment;
                cursor = end;
            }
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            var t2 = t * t;
            var t3 = t2 * t;
            return .5f * ((2f * p1) + (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public void SelectTool(int tool)
        {
            Press(tool == 1 ? tool1Button.transform : tool2Button.transform);
            var expected = stage + 1;
            if (stage >= 2)
            {
                ShowFeedback("雕刻工序已经完成，无需再选择工具。");
                return;
            }
            if (tool != expected)
            {
                ShowFeedback(stage == 0 ? "阶段 1 只能使用轮廓刻刀。" : "阶段 2 只能使用细节刻刀。");
                return;
            }
            selectedTool = tool;
            UpdateToolVisuals();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (stage >= 2) return;
            if (selectedTool != stage + 1)
            {
                ShowFeedback("请先选择当前阶段的雕刻工具。");
                return;
            }
            if (!TryGetLocalPoint(eventData, out previousPointer)) return;
            pointerActive = true;
            ProcessTraceSegment(previousPointer, previousPointer);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!pointerActive || !TryGetLocalPoint(eventData, out var current)) return;
            ProcessTraceSegment(previousPointer, current);
            previousPointer = current;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointerActive && TryGetLocalPoint(eventData, out var current))
            {
                ProcessTraceSegment(previousPointer, current);
            }
            pointerActive = false;
            TryCompleteCurrentStage();
        }

        private bool TryGetLocalPoint(PointerEventData eventData, out Vector2 local)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                stoneViewport, eventData.position, eventData.pressEventCamera, out local) && stoneViewport.rect.Contains(local);
        }

        private void ProcessTraceSegment(Vector2 from, Vector2 to)
        {
            if (stage >= 2 || stageLocked[stage]) return;
            var distances = minimumDistances[stage];
            var points = standardPoints[stage];
            var segmentWasValid = false;
            for (var i = 0; i < points.Count; i++)
            {
                var distance = DistanceToSegment(points[i], from, to);
                if (distance <= AllowedError)
                {
                    distances[i] = Mathf.Min(distances[i], distance);
                    segmentWasValid = true;
                }
            }
            if (segmentWasValid)
            {
                AddPlayerTraceSegment(from, to, stage == 0 ? ToolOneTrace : ToolTwoTrace);
            }
            RefreshCoverageAndScore();
        }

        private void AddPlayerTraceSegment(Vector2 from, Vector2 to, Color color)
        {
            AddPooledTraceShape(playerOutlinePool, playerTraceOutline, ref activePlayerOutlineImages,
                from, to, PlayerOutlineWidth, TraceOutline);
            AddPooledTraceShape(playerMainPool, playerTraceMain, ref activePlayerMainImages,
                from, to, PlayerTraceWidth, color);
        }

        private void ClearPlayerTrace()
        {
            activePlayerOutlineImages = 0;
            activePlayerMainImages = 0;
            foreach (var image in playerOutlinePool)
            {
                if (image != null) image.gameObject.SetActive(false);
            }
            foreach (var image in playerMainPool)
            {
                if (image != null) image.gameObject.SetActive(false);
            }
        }

        private void AddPooledTraceShape(List<Image> pool, Transform parent, ref int activeCount,
            Vector2 from, Vector2 to, float width, Color color)
        {
            var line = GetPooledTraceImage(pool, parent, ref activeCount, false);
            line.color = color;
            PositionLine(line.rectTransform, from, to, width);

            var dot = GetPooledTraceImage(pool, parent, ref activeCount, true);
            dot.color = color;
            dot.rectTransform.anchoredPosition = to;
            dot.rectTransform.sizeDelta = Vector2.one * width;
            dot.rectTransform.localRotation = Quaternion.identity;
        }

        private Image GetPooledTraceImage(List<Image> pool, Transform parent, ref int activeCount, bool circle)
        {
            Image image;
            if (activeCount < pool.Count)
            {
                image = pool[activeCount];
                image.gameObject.SetActive(true);
            }
            else
            {
                image = CreateVisualImage(parent, $"Trace_{pool.Count:0000}", circle ? runtimeCircleSprite : null, Color.white);
                pool.Add(image);
            }
            image.sprite = circle ? runtimeCircleSprite : null;
            activeCount++;
            return image;
        }

        private void RefreshCoverageAndScore()
        {
            var covered = 0;
            foreach (var distance in minimumDistances[stage])
            {
                if (distance <= AllowedError) covered++;
            }
            var coverage = covered / (float)minimumDistances[stage].Count;
            targetProgress = stage == 0 ? coverage * 50f : 50f + coverage * 50f;
            UpdateLiveScore();
            // Complete as soon as the coverage threshold is reached. Relying only on PointerUp
            // is unreliable when Unity loses the pointer-up event over the UI canvas.
            TryCompleteCurrentStage();
        }

        private void TryCompleteCurrentStage()
        {
            if (stage >= 2 || stageLocked[stage]) return;
            var covered = 0;
            foreach (var distance in minimumDistances[stage])
                if (distance <= AllowedError) covered++;
            if (covered / (float)minimumDistances[stage].Count >= CompletionRatio)
                CompleteCurrentStage();
        }

        private void UpdateLiveScore()
        {
            var totalRate = lockedRateSums[0] + lockedRateSums[1];
            if (!stageLocked[stage])
            {
                foreach (var distance in minimumDistances[stage]) totalRate += ScoreRateForDistance(distance);
            }
            var allPoints = standardPoints[0].Count + standardPoints[1].Count;
            carveRawScore = allPoints == 0 ? 0f : totalRate / allPoints * MaximumRawScore;
            scoreText.text = $"雕刻原始分：{carveRawScore:0.0} / 40";
        }

        private void CompleteCurrentStage()
        {
            var completedStage = stage;
            stageLocked[completedStage] = true;
            lockedRateSums[completedStage] = 0f;
            foreach (var distance in minimumDistances[completedStage])
                lockedRateSums[completedStage] += ScoreRateForDistance(distance);

            selectedTool = 0;
            if (completedStage == 0)
            {
                stage = 1;
                targetProgress = shownProgress = 50f;
                ClearPlayerTrace();
                SetVisualStage(1);
                stageHintText.text = "阶段 2：沿内部细节曲线雕刻。";
                ShowFeedback("雕刻 1 完成，请使用雕刻工具 2 处理细节。");
                AnimateStoneTransition(false);
            }
            else
            {
                stage = 2;
                targetProgress = shownProgress = 100f;
                SetVisualStage(2);
                stageHintText.text = "雕刻工序完成。";
                UpdateFinalScore();
                ShowFeedback($"雕刻工序完成。\n雕刻原始分：{carveRawScore:0.0} / 40");
                AnimateStoneTransition(true);
            }
            UpdateUiState();
            ApplyProgressVisual(shownProgress);
        }

        private void SetVisualStage(int value)
        {
            originalStoneImage.gameObject.SetActive(value == 0);
            stageOneStoneImage.gameObject.SetActive(value == 1);
            completedStoneImage.gameObject.SetActive(value >= 2);

            ApplyGuideLayerVisibility(value, true);
        }

        private void ApplyGuideLayerVisibility(int value, bool force = false)
        {
            if (!force && value == lastAppliedGuideStage) return;
            lastAppliedGuideStage = value;

            // 每个阶段只显示本阶段尚未完成的走线：
            // 阶段 0 显示外轮廓，阶段 1 显示内圈细节，完成后全部隐藏。
            var showGuide = value >= 0 && value < 2;
            if (standardCurveOutline != null)
            {
                standardCurveOutline.gameObject.SetActive(showGuide);
            }
            if (standardCurveMain != null)
            {
                standardCurveMain.gameObject.SetActive(showGuide);
            }
            if (playerTrace != null)
            {
                playerTrace.gameObject.SetActive(showGuide);
            }

            // 即使 Inspector 中意外留下多个子层，也只允许当前阶段对应的一条线可见。
            for (var curveStage = 0; curveStage < 2; curveStage++)
            {
                var active = showGuide && curveStage == value;
                if (standardOutlineStages[curveStage] != null) standardOutlineStages[curveStage].gameObject.SetActive(active);
                if (standardMainStages[curveStage] != null) standardMainStages[curveStage].gameObject.SetActive(active);
            }

            Debug.Log($"[Carving] stage={value}; guide roots active={showGuide}; progress target={targetProgress:0}%.");
        }

        private void UpdateFinalScore()
        {
            var count = standardPoints[0].Count + standardPoints[1].Count;
            carveRawScore = count == 0 ? 0f : (lockedRateSums[0] + lockedRateSums[1]) / count * MaximumRawScore;
            carveRawScore = Mathf.Clamp(carveRawScore, 0f, MaximumRawScore);
            scoreText.text = $"雕刻原始分：{carveRawScore:0.0} / 40";
        }

        public static float ScoreRateForDistance(float distance)
        {
            if (float.IsInfinity(distance) || distance > AllowedError) return 0f;
            var ratio = Mathf.Max(0f, distance) / AllowedError;
            if (ratio <= .10f) return 1f;
            if (ratio <= .25f) return .95f;
            if (ratio <= .40f) return .90f;
            if (ratio <= .55f) return .80f;
            if (ratio <= .70f) return .70f;
            if (ratio <= .85f) return .55f;
            return .35f;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            var segment = b - a;
            if (segment.sqrMagnitude < .0001f) return Vector2.Distance(point, a);
            var t = Mathf.Clamp01(Vector2.Dot(point - a, segment) / segment.sqrMagnitude);
            return Vector2.Distance(point, a + segment * t);
        }

        private void UpdateUiState()
        {
            tool1Button.interactable = stage == 0;
            tool2Button.interactable = stage == 1;
            storeButton.interactable = stage == 2;
            if (stage == 0) stageHintText.text = "阶段 1：沿外轮廓曲线雕刻。";
            UpdateToolVisuals();
            scoreText.text = $"雕刻原始分：{carveRawScore:0.0} / 40";
        }

        private void UpdateToolVisuals()
        {
            // 按钮已有成品美术；交互状态用透明度和轻微缩放表达，不能再用纯色覆盖贴图。
            tool1Image.color = stage != 0 ? new Color(1f, 1f, 1f, .48f) : Color.white;
            tool2Image.color = stage != 1 ? new Color(1f, 1f, 1f, .48f) : Color.white;
            tool1Button.transform.localScale = selectedTool == 1 ? Vector3.one * 1.04f : Vector3.one;
            tool2Button.transform.localScale = selectedTool == 2 ? Vector3.one * 1.04f : Vector3.one;
        }

        private void ApplyProgressVisual(float progress)
        {
            progressFill.fillAmount = Mathf.Clamp01(progress / 100f);
            progressText.text = $"进度条  {Mathf.RoundToInt(progress)}%";
        }

        private void OnStore()
        {
            Press(storeButton.transform);
            if (!storeDetailsAcknowledged)
            {
                storeDetailsAcknowledged = true;
                var label = storeButton.GetComponentInChildren<Text>();
                if (label != null) label.text = "确认入库";
                ShowFeedback($"雕刻工序已完成。\n\n石头：{demo.StoneDisplayName}（{demo.StoneGrade}）\n设计稿：{demo.DraftDisplayName}\n雕刻原始分：{carveRawScore:0.0} / 40\n当前阶段：雕刻完成，等待入库。\n\n关闭此详情后，点击“确认入库”进入仓库。");
                return;
            }

            completion.TrySetResult(CarvingResult.Succeeded(Mathf.RoundToInt(carveRawScore)));
            storeButton.interactable = false;
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(CarvingResult.Cancelled());
        }

        private void OnReturn()
        {
            Press(returnButton.transform);
            completion.TrySetResult(CarvingResult.Cancelled());
            returnButton.interactable = false;
        }

        private void ShowFeedback(string message)
        {
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackText.text = message;
            feedbackPanel.gameObject.SetActive(true);
            feedbackRoutine = StartCoroutine(FeedbackIn());
        }

        public void HideFeedback()
        {
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(FeedbackOut());
        }

        private IEnumerator FeedbackIn()
        {
            feedbackPanel.alpha = 0f;
            feedbackPanel.transform.localScale = Vector3.one * .86f;
            for (var time = 0f; time < .24f; time += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0f, 1f, time / .24f);
                feedbackPanel.alpha = t;
                feedbackPanel.transform.localScale = Vector3.Lerp(Vector3.one * .86f, Vector3.one, t);
                yield return null;
            }
            feedbackPanel.alpha = 1f;
            feedbackPanel.transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }

        private IEnumerator FeedbackOut()
        {
            var alpha = feedbackPanel.alpha;
            for (var time = 0f; time < .18f; time += Time.unscaledDeltaTime)
            {
                feedbackPanel.alpha = Mathf.Lerp(alpha, 0f, time / .18f);
                feedbackPanel.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * .94f, time / .18f);
                yield return null;
            }
            feedbackPanel.gameObject.SetActive(false);
            feedbackRoutine = null;
        }

        private void AnimateStoneTransition(bool completed)
        {
            if (stoneRoutine != null) StopCoroutine(stoneRoutine);
            stoneRoutine = StartCoroutine(StoneTransition(completed));
        }

        private IEnumerator StoneTransition(bool completed)
        {
            var target = drawingArea;
            var group = drawingArea.GetComponent<CanvasGroup>();
            if (group == null) group = drawingArea.gameObject.AddComponent<CanvasGroup>();
            for (var time = 0f; time < .22f; time += Time.unscaledDeltaTime)
            {
                if (group == null || target == null) yield break;
                group.alpha = Mathf.Lerp(1f, .18f, time / .22f);
                yield return null;
            }
            if (group == null || target == null) yield break;
            group.alpha = 1f;
            var peak = completed ? 1.055f : 1.025f;
            for (var time = 0f; time < .3f; time += Time.unscaledDeltaTime)
            {
                var t = time / .3f;
                target.localScale = Vector3.one * Mathf.Lerp(peak, 1f, t);
                yield return null;
            }
            target.localScale = Vector3.one;
            stoneRoutine = null;
        }

        private void Press(Transform target)
        {
            if (isActiveAndEnabled) StartCoroutine(PressRoutine(target));
        }

        private static IEnumerator PressRoutine(Transform target)
        {
            var resting = target.localScale;
            target.localScale = resting * .95f;
            yield return new WaitForSecondsRealtime(.08f);
            target.localScale = resting;
        }

        private void ReplaceFontsForChineseText()
        {
            runtimeChineseFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 30);
            if (runtimeChineseFont == null) return;
            foreach (var text in FindObjectsByType<Text>(FindObjectsInactive.Include))
                text.font = runtimeChineseFont;
        }

#if UNITY_EDITOR
        // Editor-only smoke hooks exercise exactly the same trace-processing path as pointer input.
        public void ValidationTraceCurrentStage(float offset)
        {
            if (stage >= 2) return;
            var tracedStage = stage;
            SelectTool(stage + 1);
            var points = standardPoints[stage];
            for (var i = 1; i <= points.Count; i++)
            {
                var a = points[i - 1] + Vector2.right * offset;
                var b = points[i % points.Count] + Vector2.right * offset;
                ProcessTraceSegment(a, b);
            }
            if (stage == tracedStage) TryCompleteCurrentStage();
        }

        public void ValidationTraceCurrentStageSegment(float offset)
        {
            if (stage >= 2) return;
            SelectTool(stage + 1);
            var points = standardPoints[stage];
            var segmentCount = Mathf.Min(8, points.Count - 1);
            for (var i = 1; i <= segmentCount; i++)
                ProcessTraceSegment(points[i - 1] + Vector2.right * offset, points[i] + Vector2.right * offset);
        }

        public void ValidationAttemptWithoutTool()
        {
            selectedTool = 0;
            var eventData = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, stoneViewport.position) };
            OnPointerDown(eventData);
        }

        public void ValidationClickStore() => OnStore();
        public void ValidationClickReturn() => OnReturn();
        public void ValidationCloseFeedback() => HideFeedback();
#endif
    }

}
