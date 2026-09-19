using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Design
{
    /// <summary>
    /// Self-contained controller for the design-draft black-box scene.
    /// It has no navigation, persistence, inventory, currency, stamina, or existing-module dependencies.
    /// </summary>
    public sealed class DesignDraftBlackBoxController : MonoBehaviour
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
        private static readonly Color[] PatternColors =
        {
            new Color(0.18f, 0.38f, 0.34f, 1f),
            new Color(0.25f, 0.29f, 0.28f, 1f),
            new Color(0.48f, 0.18f, 0.14f, 1f)
        };

        private StoneData[] stones;
        private int selectedStoneIndex = 1;
        private int selectedDraftIndex;
        private Coroutine carouselRoutine;
        private Coroutine feedbackRoutine;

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
            BuildLocalData();
            WireButtons();
            ReplaceFontsForChineseText();
            selectedStoneIndex = BlackBoxSceneSession.SelectedDesignGrade switch
            {
                "特级" => 0,
                "一级" => 1,
                _ => 2
            };
            for (var i = 0; i < gradeButtons.Length; i++)
                gradeButtons[i].interactable = i == selectedStoneIndex;
            selectedDraftIndex = 0;
            feedbackPanel.gameObject.SetActive(false);
            RefreshAll("中间卡片即当前选中设计稿。", false);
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
            BlackBoxSceneSession.SelectDraft(CurrentDraft.DraftId, CurrentDraft.DraftDisplayName);
            SceneManager.LoadScene("Assets/SceneModules/Carving/Scenes/Carving.unity", LoadSceneMode.Single);
        }

        public void ReturnToEntrance()
        {
            Press(returnButton.transform);
            SceneManager.LoadScene("Assets/SceneModules/Quarry/Scenes/Quarry.unity", LoadSceneMode.Single);
        }

        private void RefreshAll(string status, bool animate, float direction = 0f)
        {
            stoneNameText.text = $"当前石头：{(BlackBoxSceneSession.Current.HasStone ? BlackBoxSceneSession.Current.StoneName : CurrentStone.StoneDisplayName)}";
            stoneGradeText.text = $"石头品级：{CurrentStone.StoneGrade}";
            statusText.text = status;
            draftNameText.text = CurrentDraft.DraftDisplayName;
            requiredGradeText.text = $"对应石头品级：{CurrentDraft.RequiredStoneGrade}";
            descriptionText.text = CurrentDraft.Description;
            selectedDraftText.text = $"已选择设计稿：{CurrentDraft.DraftDisplayName}";

            for (var i = 0; i < gradeButtonImages.Length; i++)
            {
                gradeButtonImages[i].color = i == selectedStoneIndex ? SelectedGradeColor : IdleGradeColor;
                gradeButtons[i].GetComponentInChildren<Text>().color = i == selectedStoneIndex ? Gold : Color.white;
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
                draftPatternImages[slot].color = PatternColors[dataIndex % PatternColors.Length];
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
            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }

            feedbackText.text = message;
            feedbackPanel.gameObject.SetActive(true);
            if (!isActiveAndEnabled)
            {
                feedbackPanel.alpha = 1f;
                feedbackPanel.transform.localScale = Vector3.one;
                return;
            }

            feedbackRoutine = StartCoroutine(AnimateFeedbackIn());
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

            foreach (var text in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                text.font = font;
            }
        }
    }
}
