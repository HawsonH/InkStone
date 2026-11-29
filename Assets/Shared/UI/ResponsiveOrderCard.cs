using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [RequireComponent(typeof(LayoutElement))]
    public sealed class ResponsiveOrderCard : MonoBehaviour
    {
        [SerializeField] private Text title;
        [SerializeField] private Text description;
        [SerializeField] private Text requirement;
        [SerializeField] private Text availability;
        [SerializeField] private Text reward;
        [SerializeField] private RectTransform submit;
        private string lastText;
        private float lastWidth;
        private void LateUpdate() => RefreshIfNeeded();

        public void RefreshIfNeeded()
        {
            if (title == null || description == null || requirement == null || availability == null || reward == null || submit == null) return;
            var width = ((RectTransform)transform).rect.width;
            if (width <= 0f) return;
            var text = title.text + description.text + requirement.text + availability.text + reward.text;
            if (text == lastText && Mathf.Approximately(width, lastWidth)) return;
            lastText = text; lastWidth = width;
            var leftWidth = Mathf.Max(240, width - 432);
            var y = 20f;
            foreach (var label in new[] { title, description, requirement, availability })
            {
                var inset = label == title ? 144 : 80;
                var labelWidth = leftWidth - (inset - 80);
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, labelWidth);
                var settings = label.GetGenerationSettings(new Vector2(labelWidth, 0));
                var height = string.IsNullOrWhiteSpace(label.text) ? 0f : Mathf.Max(label.fontSize * 1.2f,
                    label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0, 1);
                label.rectTransform.pivot = new Vector2(0, 1);
                label.rectTransform.sizeDelta = new Vector2(labelWidth, height);
                label.rectTransform.anchoredPosition = new Vector2(inset, -y);
                if (height > 0f) y += height + 8;
            }
            var heightForContent = Mathf.Max(360, y + 16);
            var element = GetComponent<LayoutElement>();
            element.minHeight = 360;
            element.preferredHeight = heightForContent;
            reward.rectTransform.anchorMin = reward.rectTransform.anchorMax = new Vector2(1, 1);
            reward.rectTransform.pivot = new Vector2(1, 1);
            reward.rectTransform.sizeDelta = new Vector2(248, 120);
            reward.rectTransform.anchoredPosition = new Vector2(-24, -24);
            submit.anchorMin = submit.anchorMax = new Vector2(1, 0);
            submit.pivot = new Vector2(1, 0);
            submit.anchoredPosition = new Vector2(-24, 24);
            submit.sizeDelta = new Vector2(360, 168);
            if (transform.parent is RectTransform parent)
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
        }
    }
}
