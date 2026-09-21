using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Design.Contracts;

namespace InkStone.SceneModules.Design
{
    /// <summary>设计场景根节点；只从 Request 读取可选稿并返回确认结果。</summary>
    public sealed class DesignSceneRoot : MonoBehaviour, ISceneModule<DesignRequest, DesignResult>
    {
        [System.Serializable]
        private sealed class StoneData
        {
            public string StoneId;
            public string StoneDisplayName;
            public string StoneGrade;
            public DraftData[] Drafts;

            public StoneData(string id, string displayName, string grade, params DraftData[] drafts)
            {
                StoneId = id;
                StoneDisplayName = displayName;
                StoneGrade = grade;
                Drafts = drafts;
            }
        }

        [System.Serializable]
        private sealed class DraftData
        {
            public string DraftId;
            public string DraftDisplayName;
            public string Description;
            public string RequiredStoneGrade;

            public DraftData(string id, string displayName, string description, string requiredStoneGrade)
            {
                DraftId = id;
                DraftDisplayName = displayName;
                Description = description;
                RequiredStoneGrade = requiredStoneGrade;
            }
        }

        [Header("Stone selection")]
        [SerializeField] private Button[] gradeButtons;
        [SerializeField] private Image[] gradeButtonImages;
        [SerializeField] private Text stoneNameText;
        [SerializeField] private Text stoneGradeText;
        [SerializeField] private Text statusText;

        [Header("Carousel")]
        [SerializeField] private RectTransform carouselViewport;
        [SerializeField] private CanvasGroup carouselGroup;
        [SerializeField] private RectTransform[] draftCards;
        [SerializeField] private CanvasGroup[] draftCardGroups;
        [SerializeField] private Text[] draftCardNames;
        [SerializeField] private Text[] draftCardPages;
        [SerializeField] private Image[] draftPatternImages;

        [Header("Description")]
        [SerializeField] private Text draftNameText;
        [SerializeField] private Text requiredGradeText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text selectedDraftText;

        [Header("Actions")]
        [SerializeField] private Button returnButton;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button startCarvingButton;

        [Header("Feedback")]
        [SerializeField] private CanvasGroup feedbackPanel;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private static readonly Color IdleGradeColor = new Color(0.10f, 0.24f, 0.22f, 1f);
        private static readonly Color SelectedGradeColor = new Color(0.67f, 0.14f, 0.11f, 1f);
        private static readonly Color Gold = new Color(0.78f, 0.66f, 0.43f, 1f);
        private static readonly string[] DraftCardFramePaths =
        {
            "DesignUI/CardPack/DraftCardGreen",
            "DesignUI/CardPack/DraftCardPurple",
            "DesignUI/CardPack/DraftCardRed"
        };
        // The first three supplied line drawings deliberately map to the three frame
        // variants below: green, purple, then red. This same design index also drives
        // the name and description panel, so they always change together.
        private static readonly string[] DraftLineArtPaths =
        {
            "DesignUI/CardPack/DraftLineArtGreen",
            "DesignUI/CardPack/DraftLineArtPurple",
            "DesignUI/CardPack/DraftLineArtRed"
        };

        private StoneData[] stones;
        private int selectedStoneIndex = 1;
        private int selectedDraftIndex;
        private Coroutine carouselRoutine;
        private Coroutine feedbackRoutine;
        private readonly List<Sprite> runtimeArtSprites = new List<Sprite>();
        private readonly Dictionary<string, Sprite> artworkSpriteCache = new Dictionary<string, Sprite>();
        private readonly TaskCompletionSource<DesignResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private DesignRequest request;
        private CancellationTokenRegistration cancellationRegistration;

        public SceneId Id => DesignSceneId.Value;
        public Task<DesignResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("Design scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, DesignRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null) throw new InvalidOperationException("Design must receive a request before it starts.");
            stones = new[]
            {
                new StoneData(
                    request.Stone.StoneId,
                    request.Stone.DisplayName,
                    request.Stone.GradeDisplayName,
                    request.AvailableDesigns.Select(item => new DraftData(item.DesignId, item.DisplayName, item.Description, request.Stone.GradeDisplayName)).ToArray())
            };
            selectedStoneIndex = 0;
            selectedDraftIndex = 0;
            for (var i = 0; i < gradeButtons.Length; i++) gradeButtons[i].interactable = i == 0;
            RefreshAll("请选择与当前原石匹配的设计稿。", false);
            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(DesignResult.Cancelled()));
        }

        public int SelectedStoneIndex => selectedStoneIndex;
        public int SelectedDraftIndex => selectedDraftIndex;
        public string CurrentStoneId => CurrentStone.StoneId;
        public string CurrentStoneName => CurrentStone.StoneDisplayName;
        public string CurrentStoneGrade => CurrentStone.StoneGrade;
        public string CurrentDraftId => CurrentDraft.DraftId;
        public string CurrentDraftName => CurrentDraft.DraftDisplayName;
        public string CurrentDraftDescription => CurrentDraft.Description;
        public string CurrentDraftRequiredGrade => CurrentDraft.RequiredStoneGrade;
        public string FeedbackMessage => feedbackText != null ? feedbackText.text : string.Empty;
        public int CurrentDraftCount => CurrentStone.Drafts.Length;
        public bool IsFeedbackVisible => feedbackPanel != null && feedbackPanel.gameObject.activeSelf;

        private StoneData CurrentStone => stones[selectedStoneIndex];
        private DraftData CurrentDraft => CurrentStone.Drafts[selectedDraftIndex];

        private void Awake()
        {
            HideDesignHeader();
            RemoveFeedbackOverlay();
            HideGradeLabels();
            HideCurrentStonePanel();
            HideDraftCardLabels();
            BuildLocalData();
            WireButtons();
            ReplaceFontsForChineseText();
            ApplyDesignArtwork();
            selectedStoneIndex = 1;
            for (var i = 0; i < gradeButtons.Length; i++)
                gradeButtons[i].interactable = i == selectedStoneIndex;
            selectedDraftIndex = 0;
            RefreshAll("中间卡片即当前选中设计稿。", false);
        }

        private void ApplyDesignArtwork()
        {
            ApplyImageArtwork("InkBackground", "DesignUI/DesignBackground", false, false);
            ApplyImageArtwork("CurrentStonePanel", "DesignUI/Frames/LandscapePanel", false, true);
            HideSolidChildImages("CurrentStonePanel");
            LayoutCurrentStoneText();
            // 中部使用提供的竖向卡槽框；旧的叠卡和纯色卡片不再参与渲染。
            ApplyImageArtwork("CarouselFrame", "DesignUI/CardPack/CardSlotLeft", true, false);
            ApplyDraftCardFrames();
            ApplyImageArtwork("DraftInfoPanel", "DesignUI/Frames/LandscapePanel", false, true);
            HideSolidChildImages("DraftInfoPanel");
            ApplyArtworkToObject("CarouselHint", "DesignUI/CardPack/SwipeHint", true, false);
            PlaceArtwork("CarouselHint", new Vector2(0f, -210f));

            ApplyButtonArtwork(returnButton, "DesignUI/CardPack/Return");
            ApplyButtonArtwork(startCarvingButton, "DesignUI/CardPack/Start");
            SetCarouselTextColor(Color.black);
            RemoveTopColorOverlays();
            SetImageAlpha("BottomInkWash", 0f);
            DisableFlatGreenBackgrounds();
        }

        private void HideDesignHeader()
        {
            // The header has been removed from the design screen. Do this at runtime too,
            // so an already-open scene cannot restore the legacy title on Play.
            foreach (var objectName in new[] { "TitleArea", "Title", "Subtitle" })
            {
                var target = FindObjectTransform(objectName);
                if (target != null) target.gameObject.SetActive(false);
            }
        }

        private void RemoveFeedbackOverlay()
        {
            // This screen no longer uses the legacy black-box feedback dialog or its dimmer.
            if (feedbackPanel != null) feedbackPanel.gameObject.SetActive(false);
        }

        private void RemoveTopColorOverlays()
        {
            // Remove any legacy, sprite-less colour layer that covers the very top of the
            // portrait canvas. This handles both the named wash and stale in-memory copies.
            foreach (var image in FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                if (image == null || image.gameObject.scene != gameObject.scene || image.sprite != null) continue;
                var rect = image.rectTransform;
                if (rect.anchorMin.y >= .87f && rect.anchorMax.y >= .99f)
                {
                    image.gameObject.SetActive(false);
                }
            }
        }

        private void HideGradeLabels()
        {
            foreach (var gradeButton in gradeButtons)
            {
                if (gradeButton == null) continue;
                foreach (var label in gradeButton.GetComponentsInChildren<Text>(true)) label.enabled = false;
            }
        }

        private void HideCurrentStonePanel()
        {
            var panel = FindObjectTransform("CurrentStonePanel");
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void HideDraftCardLabels()
        {
            foreach (var card in draftCards)
            {
                if (card == null) continue;
                foreach (var label in card.GetComponentsInChildren<Text>(true)) label.enabled = false;
            }
        }

        private void SetCarouselTextColor(Color color)
        {
            if (stoneNameText != null) stoneNameText.color = color;
            if (stoneGradeText != null) stoneGradeText.color = color;
            if (statusText != null) statusText.color = color;

            foreach (var text in draftCardNames)
            {
                if (text != null) text.color = color;
            }

            foreach (var text in draftCardPages)
            {
                if (text != null) text.color = color;
            }
        }

        /// <summary>
        /// Keeps the supplied frame/button artwork and text, while removing every remaining
        /// sprite-less teal Image left by the legacy layout (header wash, selector blocks and
        /// action-area washes). The invisible graphics retain their raycast targets, so the
        /// existing selector and paging button interactions continue to work.
        /// </summary>
        private void DisableFlatGreenBackgrounds()
        {
            foreach (var image in FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                if (image == null || image.gameObject.scene != gameObject.scene || image.sprite != null || image.color.a <= .01f) continue;

                var color = image.color;
                var isTeal = color.g > color.r * 1.25f && color.g > color.b * 1.03f;
                if (!isTeal) continue;

                color.a = 0f;
                image.color = color;
            }
        }

        private void ApplyDraftCardFrames()
        {
            for (var index = 0; index < draftCards.Length; index++)
            {
                var card = draftCards[index];
                if (card == null) continue;

                card.gameObject.SetActive(true);
                ApplyDraftCardFrame(card, index);

                // The supplied line-art images are deliberate card content. Hide only the
                // legacy decorative blocks; never disable the current card's line-art layer.
                var patternImage = index < draftPatternImages.Length ? draftPatternImages[index] : null;
                foreach (var image in card.GetComponentsInChildren<Image>(true))
                {
                    if (image != card.GetComponent<Image>() && image != patternImage) image.enabled = false;
                }

                if (patternImage != null) patternImage.enabled = true;
            }
        }

        private void ApplyDraftCardFrame(RectTransform card, int designIndex)
        {
            if (card == null) return;
            ApplySprite(card.GetComponent<Image>(), DraftCardFramePaths[designIndex % DraftCardFramePaths.Length], true, false);
        }

        private void ApplyDraftLineArt(int slot, int designIndex)
        {
            if (slot < 0 || slot >= draftPatternImages.Length) return;

            var lineArt = draftPatternImages[slot];
            if (lineArt == null) return;

            lineArt.enabled = true;
            lineArt.raycastTarget = false;
            ApplySprite(lineArt, DraftLineArtPaths[designIndex % DraftLineArtPaths.Length], true, false);
        }

        private void HideSolidChildImages(string rootName)
        {
            var root = FindObjectTransform(rootName);
            if (root == null) return;

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.transform != root) image.enabled = false;
            }
        }

        private void LayoutCurrentStoneText()
        {
            // The horizontal frame has a thick stone border. Keep both information lines
            // inside its paper area rather than allowing the legacy full-panel labels to
            // overlap the border.
            SetTextRect(stoneNameText, new Vector2(.12f, .51f), new Vector2(.88f, .79f));
            SetTextRect(stoneGradeText, new Vector2(.12f, .21f), new Vector2(.88f, .49f));
        }

        private static void SetTextRect(Text text, Vector2 anchorMin, Vector2 anchorMax)
        {
            if (text == null) return;
            var rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            text.alignment = TextAnchor.MiddleLeft;
        }

        private void ApplyArtworkToObject(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            var target = FindObjectTransform(objectName);
            if (target == null) return;

            var image = target.GetComponent<Image>();
            if (image == null)
            {
                // CarouselHint is a Text graphic. Unity permits only one Graphic on a
                // GameObject, so artwork must be hosted by a child instead of trying to
                // add Image alongside Text on the same object.
                var artwork = target.Find("Artwork") as RectTransform;
                if (artwork == null)
                {
                    var artworkObject = new GameObject(
                        "Artwork",
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Image));
                    artwork = artworkObject.GetComponent<RectTransform>();
                    artwork.SetParent(target, false);
                    artwork.anchorMin = Vector2.zero;
                    artwork.anchorMax = Vector2.one;
                    artwork.offsetMin = Vector2.zero;
                    artwork.offsetMax = Vector2.zero;
                }

                image = artwork.GetComponent<Image>();
            }

            if (image == null) return;
            image.raycastTarget = false;
            ApplySprite(image, resourcePath, preserveAspect, sliced);
            foreach (var label in target.GetComponents<Text>()) label.enabled = false;
        }

        private void PlaceArtwork(string objectName, Vector2 anchoredPosition)
        {
            var target = FindObjectTransform(objectName) as RectTransform;
            if (target != null) target.anchoredPosition = anchoredPosition;
        }

        private Transform FindObjectTransform(string objectName)
        {
            // SceneRoot and PortraitCanvas are siblings. Search the active scene rather
            // than assuming that the first Canvas is the UI root.
            foreach (var candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (candidate.gameObject.scene == gameObject.scene && candidate.name == objectName) return candidate;
            }

            return null;
        }

        private Transform GetUiRoot() => transform.root;

        private void ApplyImageArtwork(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            var target = FindObjectTransform(objectName);
            if (target != null) ApplySprite(target.GetComponent<Image>(), resourcePath, preserveAspect, sliced);
        }

        private void ApplyButtonArtwork(Button button, string resourcePath)
        {
            if (button == null) return;
            ApplySprite(button.GetComponent<Image>(), resourcePath, true, false);
            foreach (var label in button.GetComponentsInChildren<Text>(true)) label.enabled = false;
        }

        private void ApplySprite(Image image, string resourcePath, bool preserveAspect, bool sliced)
        {
            if (image == null) return;
            if (!artworkSpriteCache.TryGetValue(resourcePath, out var sprite))
            {
                var texture = Resources.Load<Texture2D>(resourcePath);
                if (texture == null)
                {
                    Debug.LogWarning($"[Design] Missing artwork at Resources/{resourcePath}.");
                    return;
                }

                sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0u, SpriteMeshType.FullRect, GetFrameBorder(resourcePath));
                runtimeArtSprites.Add(sprite);
                artworkSpriteCache.Add(resourcePath, sprite);
            }

            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = Color.white;
        }

        private static Vector4 GetFrameBorder(string resourcePath)
        {
            return resourcePath.Contains("LandscapePanel", StringComparison.Ordinal) ? new Vector4(130f, 130f, 130f, 130f) :
                resourcePath.Contains("Portrait", StringComparison.Ordinal) || resourcePath.Contains("DraftCard", StringComparison.Ordinal)
                    ? new Vector4(100f, 100f, 100f, 100f) : Vector4.zero;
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

        private void BuildLocalData()
        {
            stones = new[]
            {
                new StoneData("stone_special_demo", "端砚原石", "特级",
                    new DraftData("draft_special_cloud_dragon", "云龙纹端砚", "以云气与龙纹构成主视觉，适合纹理细腻、完整度高的特级石材。", "特级"),
                    new DraftData("draft_special_landscape", "山水全景端砚", "以山峦、流水和留白构成完整画面，需要较大且稳定的石面。", "特级"),
                    new DraftData("draft_special_double_fish", "双鱼戏水端砚", "以双鱼与水纹装饰砚面，适合色泽温润、纹理丰富的优质端石。", "特级")),
                new StoneData("stone_first_demo", "端砚原石", "一级",
                    new DraftData("draft_first_classic_rectangle", "经典矩形端砚", "结构规整、实用耐看，适合大多数质地稳定的端砚原石。", "一级"),
                    new DraftData("draft_first_landscape_space", "山水留白端砚", "以简洁山形和留白表现自然意境，兼顾观赏与实用。", "一级"),
                    new DraftData("draft_first_cloud_border", "云纹边饰端砚", "在砚台边缘加入云纹装饰，适合具有自然纹理的石材。", "一级")),
                new StoneData("stone_second_demo", "端砚原石", "二级",
                    new DraftData("draft_second_simple_small", "简约小砚", "造型简洁，优先保留石材完整度，适合较小或纹理普通的石料。", "二级"),
                    new DraftData("draft_second_plain_rounded", "素面圆角砚", "以平整砚面和圆润边角为主，制作风险较低。", "二级"),
                    new DraftData("draft_second_basic_inkwell", "基础墨池砚", "突出实用墨池结构，适合初步练习雕刻与打磨。", "二级"))
            };
        }

        private void WireButtons()
        {
            for (var i = 0; i < gradeButtons.Length; i++)
            {
                var captured = i;
                gradeButtons[i].onClick.AddListener(() => SelectStoneGrade(captured));
            }

            previousButton.onClick.AddListener(ShowPreviousDraft);
            nextButton.onClick.AddListener(ShowNextDraft);
            startCarvingButton.onClick.AddListener(StartCarving);
            returnButton.onClick.AddListener(ReturnToEntrance);
            feedbackCloseButton.onClick.AddListener(HideFeedback);
        }

        public void SelectStoneGrade(int index)
        {
            if (index < 0 || index >= stones.Length)
            {
                return;
            }

            selectedStoneIndex = index;
            selectedDraftIndex = 0;
            RefreshAll($"已切换为{CurrentStone.StoneGrade}石头设计稿库。", true);
            Press(gradeButtons[index].transform);
        }

        public void ShowPreviousDraft()
        {
            selectedDraftIndex = (selectedDraftIndex - 1 + CurrentDraftCount) % CurrentDraftCount;
            RefreshAll("已浏览上一张设计稿。", true, -1f);
            Press(previousButton.transform);
        }

        public void ShowNextDraft()
        {
            selectedDraftIndex = (selectedDraftIndex + 1) % CurrentDraftCount;
            RefreshAll("已浏览下一张设计稿。", true, 1f);
            Press(nextButton.transform);
        }

        public void StartCarving()
        {
            Press(startCarvingButton.transform);
            completion.TrySetResult(DesignResult.Confirmed(CurrentDraft.DraftId, 75 + selectedDraftIndex * 5));
        }

        public void ReturnToEntrance()
        {
            Press(returnButton.transform);
            completion.TrySetResult(DesignResult.Cancelled());
        }

        private void RefreshAll(string status, bool animate, float direction = 0f)
        {
            stoneNameText.text = $"当前石头：{CurrentStone.StoneDisplayName}";
            stoneGradeText.text = $"石头品级：{CurrentStone.StoneGrade}";
            statusText.text = status;
            draftNameText.text = CurrentDraft.DraftDisplayName;
            requiredGradeText.text = $"对应石头品级：{CurrentDraft.RequiredStoneGrade}";
            descriptionText.text = CurrentDraft.Description;
            selectedDraftText.text = $"已选择设计稿：{CurrentDraft.DraftDisplayName}";

            for (var i = 0; i < gradeButtonImages.Length; i++)
            {
                if (gradeButtonImages[i] == null) continue;

                // The old teal/red rectangular fills are intentionally removed. The stone
                // workshop backdrop remains visible and the labels stay readable in black.
                var background = gradeButtonImages[i].color;
                background.a = 0f;
                gradeButtonImages[i].color = background;

                if (i >= gradeButtons.Length || gradeButtons[i] == null) continue;
                var label = gradeButtons[i].GetComponentInChildren<Text>(true);
                if (label != null) label.color = Color.black;
            }

            RefreshCards();
            if (animate && isActiveAndEnabled)
            {
                if (carouselRoutine != null)
                {
                    StopCoroutine(carouselRoutine);
                }

                carouselRoutine = StartCoroutine(AnimateCarousel(direction));
            }
        }

        private void RefreshCards()
        {
            for (var slot = 0; slot < draftCards.Length; slot++)
            {
                var offset = slot - 1;
                var dataIndex = (selectedDraftIndex + offset + CurrentDraftCount) % CurrentDraftCount;
                var draft = CurrentStone.Drafts[dataIndex];
                draftCards[slot].gameObject.name = $"DraftCard_{draft.DraftId}";
                draftCardNames[slot].text = draft.DraftDisplayName;
                draftCardPages[slot].text = $"第 {dataIndex + 1} / {CurrentDraftCount} 张";
                ApplyDraftCardFrame(draftCards[slot], dataIndex);
                ApplyDraftLineArt(slot, dataIndex);
                var center = slot == 1;
                draftCards[slot].anchoredPosition = new Vector2(offset * 300f, 0f);
                draftCards[slot].localScale = center ? Vector3.one : Vector3.one * 0.78f;
                draftCardGroups[slot].alpha = center ? 1f : 0.46f;
            }
        }

        private IEnumerator AnimateCarousel(float direction)
        {
            carouselGroup.alpha = 0.35f;
            var start = new Vector2(direction * 90f, 0f);
            carouselViewport.anchoredPosition = start;
            for (var time = 0f; time < 0.28f; time += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0f, 1f, time / 0.28f);
                carouselGroup.alpha = Mathf.Lerp(0.35f, 1f, t);
                carouselViewport.anchoredPosition = Vector2.Lerp(start, Vector2.zero, t);
                yield return null;
            }

            carouselGroup.alpha = 1f;
            carouselViewport.anchoredPosition = Vector2.zero;
            carouselRoutine = null;
        }

        private void ShowFeedback(string message)
        {
            // The feedback dialog was a legacy black-box testing window and must never
            // cover the design screen again.
            RemoveFeedbackOverlay();
        }

        private IEnumerator AnimateFeedbackIn()
        {
            feedbackPanel.alpha = 0f;
            feedbackPanel.transform.localScale = Vector3.one * 0.86f;
            for (var time = 0f; time < 0.25f; time += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0f, 1f, time / 0.25f);
                feedbackPanel.alpha = t;
                feedbackPanel.transform.localScale = Vector3.Lerp(Vector3.one * 0.86f, Vector3.one, t);
                yield return null;
            }

            feedbackPanel.alpha = 1f;
            feedbackPanel.transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }

        public void HideFeedback()
        {
            if (!isActiveAndEnabled)
            {
                feedbackPanel.gameObject.SetActive(false);
                return;
            }

            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }

            feedbackRoutine = StartCoroutine(AnimateFeedbackOut());
        }

        private IEnumerator AnimateFeedbackOut()
        {
            var startAlpha = feedbackPanel.alpha;
            for (var time = 0f; time < 0.18f; time += Time.unscaledDeltaTime)
            {
                feedbackPanel.alpha = Mathf.Lerp(startAlpha, 0f, time / 0.18f);
                yield return null;
            }

            feedbackPanel.gameObject.SetActive(false);
            feedbackRoutine = null;
        }

        private void Press(Transform target)
        {
            if (isActiveAndEnabled)
            {
                StartCoroutine(PressRoutine(target));
            }
        }

        private static IEnumerator PressRoutine(Transform target)
        {
            var restingScale = target.localScale;
            target.localScale = restingScale * 0.95f;
            yield return new WaitForSecondsRealtime(0.09f);
            target.localScale = restingScale;
        }

        private void ReplaceFontsForChineseText()
        {
            var fontNames = new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" };
            var font = Font.CreateDynamicFontFromOSFont(fontNames, 28);
            if (font == null)
            {
                return;
            }

            foreach (var text in FindObjectsByType<Text>(FindObjectsInactive.Include))
            {
                text.font = font;
            }
        }

        private void OnDestroy()
        {
            foreach (var sprite in runtimeArtSprites)
            {
                if (sprite != null) Destroy(sprite);
            }
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(DesignResult.Cancelled());
        }
    }
}
