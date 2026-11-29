using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Text))]
    public sealed class UiTextStyle : MonoBehaviour
    {
        private const float MinimumScale = .6f;
        // Button art has an icon on one side and a framed border; keep text clear of both.
        private const float ButtonTextWidth = .86f;
        [SerializeField] private UiTextRole role = UiTextRole.Body;
        [SerializeField, Min(0)] private int maximumFontSize;
        private string fittedText;
        private Vector2 fittedSize;
        private Text label;
        private Text Label => label != null ? label : label = GetComponent<Text>();
        public UiTextRole Role => role;
        public void Configure(UiTextRole value) { role = value; Apply(); }
        public void SetMaximumFontSize(int value)
        {
            maximumFontSize = Mathf.Max(0, value);
            Apply();
        }
        private void OnEnable() => Apply();
        private void LateUpdate()
        {
            var text = Label;
            if (text.text != fittedText || text.rectTransform.rect.size != fittedSize) Fit(text);
        }

        public void Apply()
        {
            var theme = UiTheme.Current;
            if (theme == null || theme.Font == null) return;
            var label = Label;
            label.font = theme.Font;
            label.fontSize = BaseSize;
            label.fontStyle = role == UiTextRole.Title ? FontStyle.Bold : FontStyle.Normal;
            label.resizeTextForBestFit = false;
            label.color = role == UiTextRole.Caption ? theme.MutedInk : theme.Ink;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            fittedText = null;
        }

        private int BaseSize
        {
            get
            {
                var size = role switch { UiTextRole.Title => 60, UiTextRole.Emphasis => 48, UiTextRole.Body => 42, _ => 36 };
                return maximumFontSize > 0 ? Mathf.Min(maximumFontSize, size) : size;
            }
        }

        // Longer translations of button captions shrink toward a readable floor instead of wrapping or
        // spilling past the button art. Other text keeps its role size and wraps normally.
        private void Fit(Text label)
        {
            fittedText = label.text;
            fittedSize = label.rectTransform.rect.size;
            if (label.font == null || fittedSize.x <= 0 || string.IsNullOrEmpty(fittedText)) return;
            if (fittedText.IndexOf('\n') >= 0 || !IsButtonCaption())
            {
                label.fontSize = BaseSize;
                return;
            }
            var minimum = Mathf.CeilToInt(BaseSize * MinimumScale);
            var size = BaseSize;
            for (; size > minimum; size -= 2)
            {
                label.fontSize = size;
                if (Fits(label)) break;
            }
            label.fontSize = size;
        }

        // Cards that are clickable as a whole carry several texts; only single-caption buttons are fitted.
        private bool IsButtonCaption()
        {
            var parent = transform.parent;
            return parent != null && parent.GetComponent<Button>() != null
                && parent.GetComponentsInChildren<Text>(true).Length == 1;
        }

        private bool Fits(Text label)
        {
            var settings = label.GetGenerationSettings(new Vector2(fittedSize.x, 0));
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            var width = label.cachedTextGeneratorForLayout.GetPreferredWidth(fittedText, settings) / label.pixelsPerUnit;
            return width <= fittedSize.x * ButtonTextWidth;
        }
    }
}
