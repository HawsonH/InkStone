using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Quarry.Contracts;

namespace InkStone.SceneModules.Quarry
{
    /// <summary>采石场景根节点；开采结果只作为意图返回给 GameFlow。</summary>
    public sealed class QuarrySceneRoot : MonoBehaviour, ISceneModule<QuarryRequest, QuarryResult>
    {
        private const string MineId = "mine_duanxi_laokeng_demo";
        private const string MineName = "端溪 · 老坑";
        private const string StoneName = "端砚原石";
        private const string StoneDescription = "老坑石质细腻、纹理稳定，适合制作端砚。";
        private const string RawProcessState = "原石，尚未开始设计";
        private const float MaximumProgress = 100f;
        private const float StrikeCooldown = .18f;
        private const float ForceRoundTripDuration = 3f;
        private const float PickaxeAnimationDuration = .26f;

        [Serializable]
        private sealed class MinedStoneData
        {
            public string StoneId;
            public string DisplayName;
            public string MineId;
            public string MineDisplayName;
            public string Grade;
            public int StoneScore;
            public float ValueMultiplier;
            public string ProcessState;
            public string Description;
        }

        [Header("顶部信息与进度")]
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;
        [SerializeField] private Text strikeGainText;

        [Header("力度条")]
        [SerializeField] private RectTransform forceBar;
        [SerializeField] private RectTransform forcePointer;
        [SerializeField] private Image[] forceZoneImages;
        [SerializeField] private Text currentForceText;

        [Header("原石操作区")]
        [SerializeField] private Button stoneButton;
        [SerializeField] private RectTransform floatingStone;
        [SerializeField] private Image stoneHighlight;
        [SerializeField] private Image impactFlash;
        [SerializeField] private Image[] debrisImages;

        [Header("主页面按钮")]
        [SerializeField] private Button designButton;
        [SerializeField] private Button warehouseButton;
        [SerializeField] private Button viewStoneButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button returnButton;

        [Header("获得原石窗口")]
        [SerializeField] private CanvasGroup rewardWindow;
        [SerializeField] private RectTransform rewardCard;
        [SerializeField] private Image rewardGlow;
        [SerializeField] private Text rewardNameText;
        [SerializeField] private Text rewardIdText;
        [SerializeField] private Text rewardMineText;
        [SerializeField] private Text rewardGradeText;
        [SerializeField] private Text rewardScoreText;
        [SerializeField] private Text rewardMultiplierText;
        [SerializeField] private Text rewardStateText;
        [SerializeField] private Text rewardDescriptionText;
        [SerializeField] private Button rewardDesignButton;
        [SerializeField] private Button rewardWarehouseButton;
        [SerializeField] private Button rewardCloseButton;

        [Header("状态提示窗口")]
        [SerializeField] private CanvasGroup messageWindow;
        [SerializeField] private Text messageText;
        [SerializeField] private Button messageCloseButton;

        [Header("重新开采确认窗口")]
        [SerializeField] private CanvasGroup confirmWindow;
        [SerializeField] private Text confirmText;
        [SerializeField] private Button confirmRestartButton;
        [SerializeField] private Button cancelRestartButton;

        private static readonly int[] ZoneMultipliers = { 1, 2, 3, 3, 2, 1 };
        private static readonly Color[] ZoneBaseColors =
        {
            new Color(.30f, .39f, .36f, 1f), new Color(.51f, .43f, .24f, 1f), new Color(.66f, .17f, .12f, 1f),
            new Color(.66f, .17f, .12f, 1f), new Color(.51f, .43f, .24f, 1f), new Color(.30f, .39f, .36f, 1f)
        };

        private MinedStoneData currentStone;
        private float targetProgress;
        private float displayedProgress;
        private float nextStrikeTime;
        private float floatingBaseY;
        private float forceMotionStartTime;
        private int selectedZone = -1;
        private int selectedMultiplier = 1;
        private bool completed;
        private bool striking;
        private Coroutine rewardRoutine;
        private Coroutine strikeRoutine;
        private Coroutine gainRoutine;
        private Coroutine pickaxeRoutine;
        private RectTransform pickaxeCursor;
        private Button mineNameButton;
        private Font runtimeChineseFont;
        private readonly List<Sprite> runtimeArtSprites = new List<Sprite>();
        private readonly TaskCompletionSource<QuarryResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private QuarryRequest request;
        private CancellationTokenRegistration cancellationRegistration;

        public SceneId Id => QuarrySceneId.Value;
        public Task<QuarryResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
            {
                throw new ArgumentException("Quarry scene id does not match its navigation context.", nameof(sceneContext));
            }
        }

        public void Initialize(SceneModuleContext sceneContext, QuarryRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext))
            {
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            }

            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null)
            {
                throw new InvalidOperationException("Quarry must receive a request before it starts.");
            }

            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(QuarryResult.Cancelled()));
        }

        private void Awake()
        {
            ReplaceFontsForChineseText();
            ApplyQuarryArtwork();
            ConfigureMineNameButton();
            CreatePickaxeCursor();
            stoneButton.onClick.AddListener(OnStoneClicked);
            designButton.onClick.AddListener(OnDesign);
            warehouseButton.onClick.AddListener(OnWarehouse);
            viewStoneButton.onClick.AddListener(OpenCurrentStone);
            returnButton.onClick.AddListener(OnReturn);
            rewardDesignButton.onClick.AddListener(OnDesign);
            rewardWarehouseButton.onClick.AddListener(OnWarehouse);
            rewardCloseButton.onClick.AddListener(CloseReward);
            messageCloseButton.onClick.AddListener(HideMessage);
            restartButton.gameObject.SetActive(false);
            confirmWindow.gameObject.SetActive(false);

            floatingBaseY = floatingStone.anchoredPosition.y;
            SetWindowImmediate(rewardWindow, false);
            SetWindowImmediate(messageWindow, false);
            SetWindowImmediate(confirmWindow, false);
            forceMotionStartTime = Time.unscaledTime;
            UpdateAutomaticForce();
            ResetRound();
        }

        private void ConfigureMineNameButton()
        {
            var header = FindRectTransform("Header");
            if (header == null)
            {
                Debug.LogWarning("[Quarry] Cannot configure the mine-name button because Header is missing.");
                return;
            }

            mineNameButton = header.GetComponent<Button>();
            if (mineNameButton == null)
            {
                mineNameButton = header.gameObject.AddComponent<Button>();
            }

            mineNameButton.targetGraphic = header.GetComponent<Image>();
            mineNameButton.transition = Selectable.Transition.ColorTint;
            mineNameButton.onClick.RemoveListener(ShowMineInformation);
            mineNameButton.onClick.AddListener(ShowMineInformation);
        }

        private void ShowMineInformation()
        {
            var locationName = request?.LocationDisplayName ?? MineName;
            var materialName = request?.MaterialDisplayName ?? StoneName;
            ShowMessage($"当前矿坑：{locationName}\n可开采石材：{materialName}\n{StoneDescription}");
        }

        private void ApplyQuarryArtwork()
        {
            ApplyImageArtwork("OpaqueBackground", "QuarryUI/QuarryBackground", false, false);
            ApplyImageArtwork("DrawingArea", "QuarryUI/Frames/MainCardFrame", false, true);
            ApplyImageArtwork("DrawingAreaInnerBackground", "QuarryUI/QuarryBackground", false, false);
            ApplyImageArtwork("RawStone", "QuarryUI/RawStone", true, false);
            ApplyImageArtwork("ForceBar", "QuarryUI/Frames/StrengthBar", true, false);
            ApplyImageArtwork("Header", "QuarryUI/Buttons/MineName", false, false);

            ApplyButtonArtwork(warehouseButton, "QuarryUI/Buttons/Warehouse");
            ApplyButtonArtwork(returnButton, "QuarryUI/Buttons/Return");

            // 保留采石行为，只去除旧版色块与不在效果图中的额外主页面按钮。
            SetImageAlpha("ForceControl", 0f);
            SetImageAlpha("OpaqueStoneRegion", 0f);
            SetImageAlpha("StoneVisual", 0f);
            SetImageAlpha("ClickableStone", 0f);
            SetImageAlpha("Actions", 0f);
            SetImageAlpha("TopInkWash", 0f);
            SetImageAlpha("BottomInkWash", 0f);
            SetImageAlpha("Seal", 0f);
            HideImages("Facet", "UpperFacet", "LowerFacet", "StoneVeinOne", "StoneVeinTwo", "StoneBody", "GroundShadow");
            HideTextUnder("Header");
            HideTextUnder("ForceControl");
            RestoreProgressBar();
            foreach (var zoneImage in forceZoneImages)
            {
                if (zoneImage != null)
                {
                    zoneImage.gameObject.SetActive(false);
                }
            }
            SetActive(designButton, false);
            SetActive(viewStoneButton, false);
            SetActive(restartButton, false);

            LayoutArtwork();
            CreateMiningArea();
        }

        private void RestoreProgressBar()
        {
            // Use the supplied stone progress UI. The old black/gold rectangle was a
            // testing control, not the intended in-game progress presentation.
            var track = FindRectTransform("ProgressTrack");
            var trackImage = track == null ? null : track.GetComponent<Image>();
            if (trackImage != null)
            {
                ApplySprite(trackImage, "QuarryUI/Frames/ProgressBar", false, true);
                trackImage.preserveAspect = false;
            }

            // The frame already contains its in-world "进度条" title. Hiding the old
            // full-width fill prevents it from covering this UI at 0%.
            if (progressFill != null) progressFill.gameObject.SetActive(false);
        }

        private void CreateMiningArea()
        {
            var drawingArea = FindRectTransform("DrawingArea");
            if (drawingArea == null) return;

            // ClickableStone is a transparent input layer from the old layout. The
            // actual mining target must be a visible raw stone inside the framed area.
            var oldRegion = FindRectTransform("OpaqueStoneRegion");
            if (oldRegion != null) oldRegion.gameObject.SetActive(false);

            // Do not keep a Button whose parent has just been hidden and moved. A new
            // clean hit area is created over the rock, so both mouse and touch input
            // always reach OnStoneClicked.
            if (stoneButton != null) stoneButton.gameObject.SetActive(false);

            var stoneObject = new GameObject(
                "MiningRockVisual",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            var miningRock = stoneObject.GetComponent<RectTransform>();
            miningRock.SetParent(drawingArea, false);
            SetAnchors(miningRock, .18f, .20f, .82f, .76f);

            var rockImage = stoneObject.GetComponent<Image>();
            rockImage.raycastTarget = false;
            ApplySprite(rockImage, "QuarryUI/RawStone", true, false);
            floatingStone = miningRock;

            var hitAreaObject = new GameObject(
                "MiningRockHitArea",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            var hitArea = hitAreaObject.GetComponent<RectTransform>();
            hitArea.SetParent(drawingArea, false);
            SetAnchors(hitArea, .18f, .20f, .82f, .76f);
            var hitImage = hitAreaObject.GetComponent<Image>();
            // Keep the graphic visually imperceptible, but non-zero alpha guarantees it
            // remains a valid UI raycast target on every Canvas implementation.
            hitImage.color = new Color(1f, 1f, 1f, .001f);
            hitImage.raycastTarget = true;
            stoneButton = hitAreaObject.GetComponent<Button>();
            stoneButton.targetGraphic = hitImage;
            stoneButton.interactable = true;

            if (strikeGainText != null)
            {
                strikeGainText.rectTransform.SetParent(drawingArea, false);
                SetAnchors(strikeGainText.rectTransform, .12f, .055f, .88f, .15f);
                strikeGainText.alignment = TextAnchor.MiddleCenter;
                strikeGainText.color = new Color(.94f, .90f, .79f, 1f);
            }

            if (stoneHighlight != null) stoneHighlight.gameObject.SetActive(false);
        }

        private void CreatePickaxeCursor()
        {
            if (stoneButton == null) return;

            var canvas = stoneButton.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[Quarry] Cannot create the pickaxe click indicator without a Canvas.");
                return;
            }

            var cursorObject = new GameObject(
                "PickaxeClickIndicator",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            pickaxeCursor = cursorObject.GetComponent<RectTransform>();
            pickaxeCursor.SetParent(canvas.transform, false);
            pickaxeCursor.anchorMin = new Vector2(.5f, .5f);
            pickaxeCursor.anchorMax = new Vector2(.5f, .5f);
            pickaxeCursor.pivot = new Vector2(.5f, .76f);
            pickaxeCursor.sizeDelta = new Vector2(260f, 260f);

            var image = cursorObject.GetComponent<Image>();
            image.raycastTarget = false;
            ApplySprite(image, "QuarryUI/Pickaxe", true, false);
            cursorObject.SetActive(false);
        }

        private void LayoutArtwork()
        {
            var canvasRoot = transform as RectTransform;
            if (canvasRoot == null)
            {
                return;
            }

            SetAnchors(FindRectTransform("Header"), .08f, .89f, .55f, .97f);
            SetAnchors(FindRectTransform("DrawingArea"), .07f, .32f, .84f, .84f);
            SetAnchors(FindRectTransform("ForceControl"), .84f, .10f, .98f, .91f);
            SetAnchors(FindRectTransform("ForceBar"), .14f, .04f, .86f, .96f);
            SetAnchors(FindRectTransform("OpaqueStoneRegion"), .05f, .06f, .81f, .90f);

            // The new stone artwork fills DrawingArea, while ClickableStone used to be
            // constrained to the smaller legacy OpaqueStoneRegion. Keep one transparent
            // input layer above all artwork in DrawingArea so decorative graphics cannot
            // consume the click before the mining button receives it.
            var drawingArea = FindRectTransform("DrawingArea");
            var stoneButtonRect = stoneButton == null ? null : stoneButton.GetComponent<RectTransform>();
            if (drawingArea != null && stoneButtonRect != null)
            {
                stoneButtonRect.SetParent(drawingArea, false);
                SetAnchors(stoneButtonRect, 0f, 0f, 1f, 1f);
                stoneButtonRect.SetAsLastSibling();

                var targetImage = stoneButton.targetGraphic as Image;
                if (targetImage != null)
                {
                    targetImage.raycastTarget = true;
                }
                stoneButton.interactable = true;
            }

            var progressTrack = FindRectTransform("ProgressTrack");
            if (progressTrack != null)
            {
                progressTrack.SetParent(canvasRoot, false);
                PlaceBelowModalLayers(progressTrack);
                SetAnchors(progressTrack, .07f, .19f, .93f, .28f);
            }

            if (progressText != null)
            {
                if (progressTrack != null) progressText.rectTransform.SetParent(progressTrack, false);
                SetAnchors(progressText.rectTransform, .69f, .26f, .88f, .74f);
                progressText.color = new Color(.19f, .14f, .09f, 1f);
                progressText.enabled = true;
            }

            SetAnchors(returnButton.GetComponent<RectTransform>(), .09f, .23f, .45f, .78f);
            SetAnchors(warehouseButton.GetComponent<RectTransform>(), .55f, .23f, .91f, .78f);
        }

        private void PlaceBelowModalLayers(Transform layer)
        {
            // 进度属于主页面，必须在奖励、提示、确认三类弹窗之下渲染。
            if (rewardWindow != null)
            {
                layer.SetSiblingIndex(rewardWindow.transform.GetSiblingIndex());
            }
        }

        private void ApplyImageArtwork(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                if (image.name == objectName)
                {
                    ApplySprite(image, resourcePath, preserveAspect, sliced);
                    return;
                }
            }
        }

        private void ApplyButtonArtwork(Button button, string resourcePath)
        {
            if (button == null)
            {
                return;
            }

            ApplySprite(button.GetComponent<Image>(), resourcePath, true, false);
            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                label.enabled = false;
            }
        }

        private void ApplySprite(Image image, string resourcePath, bool preserveAspect, bool sliced)
        {
            if (image == null)
            {
                return;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                Debug.LogWarning($"[Quarry] Missing artwork at Resources/{resourcePath}.");
                return;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                GetFrameBorder(resourcePath));
            runtimeArtSprites.Add(sprite);
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = Color.white;
        }

        private static Vector4 GetFrameBorder(string resourcePath)
        {
            return resourcePath.Contains("MainCardFrame", StringComparison.Ordinal) ? new Vector4(110f, 110f, 110f, 110f) :
                resourcePath.Contains("ProgressBar", StringComparison.Ordinal) ? new Vector4(75f, 75f, 75f, 75f) :
                Vector4.zero;
        }

        private void SetImageAlpha(string objectName, float alpha)
        {
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                if (image.name == objectName)
                {
                    var color = image.color;
                    color.a = alpha;
                    image.color = color;
                    return;
                }
            }
        }

        private void HideImages(params string[] objectNames)
        {
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                foreach (var objectName in objectNames)
                {
                    if (image.name == objectName)
                    {
                        image.gameObject.SetActive(false);
                        break;
                    }
                }
            }
        }

        private void HideTextUnder(string objectName)
        {
            var root = FindRectTransform(objectName);
            if (root == null)
            {
                return;
            }

            foreach (var label in root.GetComponentsInChildren<Text>(true))
            {
                label.enabled = false;
            }
        }

        private static void SetActive(Button button, bool active)
        {
            if (button != null)
            {
                button.gameObject.SetActive(active);
            }
        }

        private RectTransform FindRectTransform(string objectName)
        {
            foreach (var rectTransform in GetComponentsInChildren<RectTransform>(true))
            {
                if (rectTransform.name == objectName)
                {
                    return rectTransform;
                }
            }

            return null;
        }

        private static void SetAnchors(RectTransform rectTransform, float minX, float minY, float maxX, float maxY)
        {
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.anchorMin = new Vector2(minX, minY);
            rectTransform.anchorMax = new Vector2(maxX, maxY);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = Vector2.zero;
        }

        private void Update()
        {
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, 70f * Time.unscaledDeltaTime);
            progressFill.fillAmount = displayedProgress / MaximumProgress;
            progressText.text = $"{Mathf.RoundToInt(displayedProgress)}%";
            UpdateAutomaticForce();

            if (!striking)
            {
                var wave = Mathf.Sin(Time.unscaledTime * 1.8f);
                var position = floatingStone.anchoredPosition;
                position.y = floatingBaseY + wave * 7f;
                floatingStone.anchoredPosition = position;
                var color = stoneHighlight.color;
                color.a = .12f + (wave + 1f) * .07f;
                stoneHighlight.color = color;
            }
        }

        private void UpdateAutomaticForce()
        {
            if (forceBar == null) return;
            var rect = forceBar.rect;
            if (rect.height <= 0f) return;

            // 一个完整周期约 3 秒：顶部平滑移动到底部，再平滑返回顶部。
            var phase = Mathf.Repeat(Time.unscaledTime - forceMotionStartTime, ForceRoundTripDuration) / ForceRoundTripDuration;
            var normalizedTopToBottom = .5f - .5f * Mathf.Cos(phase * Mathf.PI * 2f);
            var y = Mathf.Lerp(rect.yMax, rect.yMin, normalizedTopToBottom);
            var zone = Mathf.Clamp(Mathf.FloorToInt(normalizedTopToBottom * 6f), 0, 5);
            if (zone != selectedZone) SetForceZone(zone);

            var pointerPosition = forcePointer.anchoredPosition;
            pointerPosition.y = y;
            forcePointer.anchoredPosition = pointerPosition;
        }

        private void SetForceZone(int zone)
        {
            selectedZone = Mathf.Clamp(zone, 0, 5);
            selectedMultiplier = ZoneMultipliers[selectedZone];
            currentForceText.text = $"当前力度：×{selectedMultiplier}";

            for (var i = 0; i < forceZoneImages.Length; i++)
            {
                var selected = i == selectedZone;
                var sameMultiplier = ZoneMultipliers[i] == selectedMultiplier;
                forceZoneImages[i].color = selected
                    ? Color.Lerp(ZoneBaseColors[i], Color.white, .32f)
                    : Color.Lerp(ZoneBaseColors[i], Color.white, sameMultiplier ? .09f : 0f);
            }
        }

        private void OnStoneClicked()
        {
            if (completed)
            {
                OpenCurrentStone();
                return;
            }

            if (Time.unscaledTime < nextStrikeTime) return;
            // 在点击处理时再次采样，确保使用点击瞬间的指针倍率。
            UpdateAutomaticForce();
            nextStrikeTime = Time.unscaledTime + StrikeCooldown;
            ShowPickaxeAtMiningRock();
            var previousProgress = targetProgress;
            var progressGain = selectedMultiplier * 10;
            targetProgress = Mathf.Min(MaximumProgress, targetProgress + progressGain);
            ShowStrikeGain(progressGain);

            if (strikeRoutine != null) StopCoroutine(strikeRoutine);
            strikeRoutine = StartCoroutine(StrikeAnimation());

            if (previousProgress < MaximumProgress && targetProgress >= MaximumProgress)
                CompleteMiningOnce();
        }

        private void ShowPickaxeAtMiningRock()
        {
            if (pickaxeCursor == null) return;

            // Input.mousePosition belongs to Unity's legacy Input Manager. This project
            // uses the new Input System, so reading it throws before a strike can update
            // progress. The target is already known after the Button click: place the
            // pickaxe at the centre of the clicked rock without reading either input API.
            var canvasRect = pickaxeCursor.parent as RectTransform;
            var miningTarget = stoneButton == null ? null : stoneButton.GetComponent<RectTransform>();
            if (canvasRect == null || miningTarget == null) return;

            var worldCentre = miningTarget.TransformPoint(miningTarget.rect.center);
            var localCentre = canvasRect.InverseTransformPoint(worldCentre);
            pickaxeCursor.anchoredPosition = new Vector2(localCentre.x, localCentre.y) + new Vector2(20f, -20f);
            pickaxeCursor.gameObject.SetActive(true);
            if (pickaxeRoutine != null) StopCoroutine(pickaxeRoutine);
            pickaxeRoutine = StartCoroutine(AnimatePickaxeClick());
        }

        private IEnumerator AnimatePickaxeClick()
        {
            for (var time = 0f; time < PickaxeAnimationDuration; time += Time.unscaledDeltaTime)
            {
                var progress = time / PickaxeAnimationDuration;
                var angle = progress < .56f
                    ? Mathf.Lerp(24f, -22f, progress / .56f)
                    : Mathf.Lerp(-22f, 0f, (progress - .56f) / .44f);
                pickaxeCursor.localRotation = Quaternion.Euler(0f, 0f, angle);
                var scale = progress < .56f ? 1f : Mathf.Lerp(1f, .82f, (progress - .56f) / .44f);
                pickaxeCursor.localScale = Vector3.one * scale;
                yield return null;
            }

            pickaxeCursor.localRotation = Quaternion.identity;
            pickaxeCursor.localScale = Vector3.one;
            pickaxeCursor.gameObject.SetActive(false);
            pickaxeRoutine = null;
        }

        private void CompleteMiningOnce()
        {
            if (completed) return;
            completed = true;
            currentStone = DrawStoneOnce();
            UpdateCompletionControls();
            PopulateRewardWindow();
            OpenReward();
        }

        private static MinedStoneData DrawStoneOnce()
        {
            // 0～99 共 100 个等概率整数：50 + 30 + 14 + 5 + 1 = 100。
            var roll = UnityEngine.Random.Range(0, 100);
            string grade;
            int score;
            float multiplier;

            if (roll < 50)      { grade = "普通石"; score = 12; multiplier = 1.00f; }
            else if (roll < 80) { grade = "良质石"; score = 14; multiplier = 1.15f; }
            else if (roll < 94) { grade = "上质石"; score = 16; multiplier = 1.35f; }
            else if (roll < 99) { grade = "珍稀石"; score = 18; multiplier = 1.70f; }
            else                { grade = "极品石"; score = 20; multiplier = 2.20f; }

            return new MinedStoneData
            {
                StoneId = $"stone_quarry_{Guid.NewGuid():N}",
                DisplayName = StoneName,
                MineId = MineId,
                MineDisplayName = MineName,
                Grade = grade,
                StoneScore = score,
                ValueMultiplier = multiplier,
                ProcessState = RawProcessState,
                Description = StoneDescription
            };
        }

        private void PopulateRewardWindow()
        {
            if (currentStone == null) return;
            rewardNameText.text = currentStone.DisplayName;
            rewardIdText.text = $"原石 ID（开发信息）\n{currentStone.StoneId}";
            rewardMineText.text = $"矿坑名称：{currentStone.MineDisplayName}";
            rewardGradeText.text = $"原石品级：{currentStone.Grade}";
            rewardScoreText.text = $"石质分：{currentStone.StoneScore} / 20";
            rewardMultiplierText.text = $"价值倍率：×{currentStone.ValueMultiplier:F2}";
            rewardStateText.text = $"工序状态：{currentStone.ProcessState}";
            rewardDescriptionText.text = $"信息介绍：{currentStone.Description}";
            var exceptional = currentStone.Grade == "珍稀石" || currentStone.Grade == "极品石";
            rewardGlow.color = exceptional ? new Color(1f, .78f, .26f, .72f) : new Color(.80f, .66f, .36f, .30f);
        }

        private void OpenCurrentStone()
        {
            if (currentStone == null)
            {
                ShowMessage("本轮尚未获得原石。\n完成开采后可查看原石信息。");
                return;
            }
            PopulateRewardWindow();
            OpenReward();
        }

        private void OpenReward()
        {
            if (rewardRoutine != null) StopCoroutine(rewardRoutine);
            rewardRoutine = StartCoroutine(AnimateReward(true));
        }

        private void CloseReward()
        {
            if (rewardRoutine != null) StopCoroutine(rewardRoutine);
            rewardRoutine = StartCoroutine(AnimateReward(false));
        }

        private IEnumerator AnimateReward(bool show)
        {
            rewardWindow.gameObject.SetActive(true);
            rewardWindow.blocksRaycasts = true;
            rewardWindow.interactable = show;
            var startAlpha = rewardWindow.alpha;
            var endAlpha = show ? 1f : 0f;
            var startScale = rewardCard.localScale;
            var endScale = show ? Vector3.one : Vector3.one * .94f;
            if (show && startAlpha <= .01f)
            {
                startScale = Vector3.one * .86f;
                rewardCard.localScale = startScale;
            }
            for (var time = 0f; time < .24f; time += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0f, 1f, time / .24f);
                rewardWindow.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                rewardCard.localScale = Vector3.Lerp(startScale, endScale, t);
                yield return null;
            }
            rewardWindow.alpha = endAlpha;
            rewardCard.localScale = endScale;
            rewardWindow.interactable = show;
            rewardWindow.blocksRaycasts = show;
            rewardWindow.gameObject.SetActive(show);
            rewardRoutine = null;
        }

        private void OnDesign()
        {
            if (currentStone == null) return;
            CloseRewardImmediate();
            completion.TrySetResult(QuarryResult.Succeeded(ToResultStone(currentStone)));
        }

        private void OnWarehouse()
        {
            if (currentStone == null) return;
            CloseRewardImmediate();
            completion.TrySetResult(QuarryResult.Succeeded(ToResultStone(currentStone)));
        }

        private void OnReturn()
        {
            completion.TrySetResult(QuarryResult.Cancelled());
        }

        private QuarriedStoneSnapshot ToResultStone(MinedStoneData stone)
        {
            var grade = stone.Grade switch
            {
                "极品石" => ("grade.supreme", "极品石"),
                "珍稀石" => ("grade.rare", "珍稀石"),
                "上质石" => ("grade.superior", "上质石"),
                "良质石" => ("grade.fine", "良质石"),
                _ => ("grade.common", "普通石")
            };
            return new QuarriedStoneSnapshot(
                $"raw-stone.{request.MaterialId}.rectangle",
                "shape.rectangle",
                "矩形",
                request.MaterialId,
                request.MaterialDisplayName,
                grade.Item1,
                grade.Item2,
                stone.StoneScore);
        }

        private void RequestRestart()
        {
            if (!completed || currentStone == null) return;
            confirmText.text = "开始新一轮开采？\n当前原石请先通过“设计”或“进入仓库”提交到正式流程。";
            SetWindowImmediate(confirmWindow, true);
        }

        private void ConfirmRestart()
        {
            SetWindowImmediate(confirmWindow, false);
            CloseRewardImmediate();
            ResetRound();
            ShowMessage("已开始新一轮开采。\n新的原石只会在进度首次达到 100% 时抽取。");
        }

        private void HideRestartConfirmation()
        {
            SetWindowImmediate(confirmWindow, false);
        }

        private void ResetRound()
        {
            completed = false;
            currentStone = null;
            targetProgress = 0f;
            displayedProgress = 0f;
            nextStrikeTime = 0f;
            progressFill.fillAmount = 0f;
            progressText.text = "0%";
            strikeGainText.text = "点击中间石块采石";
            strikeGainText.color = new Color(.94f, .90f, .79f, 1f);
            UpdateCompletionControls();
        }

        private void UpdateCompletionControls()
        {
            designButton.interactable = completed;
            warehouseButton.interactable = completed;
            viewStoneButton.interactable = completed;
            restartButton.interactable = completed;
        }

        private void ShowStrikeGain(int amount)
        {
            if (gainRoutine != null) StopCoroutine(gainRoutine);
            gainRoutine = StartCoroutine(StrikeGainAnimation(amount));
        }

        private IEnumerator StrikeGainAnimation(int amount)
        {
            strikeGainText.text = $"本次开采 +{amount}%";
            for (var time = 0f; time < .65f; time += Time.unscaledDeltaTime)
            {
                var color = new Color(1f, .78f, .30f, 1f - time / .65f * .35f);
                strikeGainText.color = color;
                yield return null;
            }
            strikeGainText.text = completed ? "开采完成 · 已获得原石" : "点击中间石块继续采石";
            strikeGainText.color = new Color(.94f, .90f, .79f, 1f);
            gainRoutine = null;
        }

        private IEnumerator StrikeAnimation()
        {
            striking = true;
            floatingStone.anchoredPosition = new Vector2(floatingStone.anchoredPosition.x, floatingBaseY);
            impactFlash.gameObject.SetActive(true);
            var flashColor = impactFlash.color;
            flashColor.a = .9f;
            impactFlash.color = flashColor;
            for (var i = 0; i < debrisImages.Length; i++)
            {
                debrisImages[i].gameObject.SetActive(true);
                var color = debrisImages[i].color;
                color.a = 1f;
                debrisImages[i].color = color;
            }

            for (var time = 0f; time < .26f; time += Time.unscaledDeltaTime)
            {
                var t = time / .26f;
                var punch = t < .28f ? Mathf.Lerp(1f, .90f, t / .28f) : Mathf.Lerp(.90f, 1f, (t - .28f) / .72f);
                floatingStone.localScale = Vector3.one * punch;
                flashColor.a = Mathf.Lerp(.9f, 0f, t);
                impactFlash.color = flashColor;
                for (var i = 0; i < debrisImages.Length; i++)
                {
                    var angle = (25f + i * 43f) * Mathf.Deg2Rad;
                    debrisImages[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (35f + 105f * t);
                    var color = debrisImages[i].color;
                    color.a = 1f - t;
                    debrisImages[i].color = color;
                }
                yield return null;
            }
            floatingStone.localScale = Vector3.one;
            impactFlash.gameObject.SetActive(false);
            foreach (var debris in debrisImages) debris.gameObject.SetActive(false);
            striking = false;
            strikeRoutine = null;
        }

        private void ShowMessage(string text)
        {
            messageText.text = text;
            SetWindowImmediate(messageWindow, true);
        }

        private void HideMessage()
        {
            SetWindowImmediate(messageWindow, false);
        }

        private void CloseRewardImmediate()
        {
            if (rewardRoutine != null) StopCoroutine(rewardRoutine);
            rewardRoutine = null;
            rewardCard.localScale = Vector3.one;
            SetWindowImmediate(rewardWindow, false);
        }

        private static void SetWindowImmediate(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.gameObject.SetActive(visible);
        }

        private void ReplaceFontsForChineseText()
        {
            runtimeChineseFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 30);
            if (runtimeChineseFont == null) return;
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = runtimeChineseFont;
        }

        private void OnDestroy()
        {
            Dispose();
            if (mineNameButton != null) mineNameButton.onClick.RemoveListener(ShowMineInformation);
            if (runtimeChineseFont != null) Destroy(runtimeChineseFont);
            foreach (var sprite in runtimeArtSprites)
            {
                if (sprite != null) Destroy(sprite);
            }
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(QuarryResult.Cancelled());
        }
    }
}
