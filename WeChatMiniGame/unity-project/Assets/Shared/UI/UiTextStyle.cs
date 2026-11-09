using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Text))]
    public sealed class UiTextStyle : MonoBehaviour
    {
        [SerializeField] private UiTextRole role = UiTextRole.Body;
        public UiTextRole Role => role;
        public void Configure(UiTextRole value) { role = value; Apply(); }
        private void OnEnable() => Apply();
        public void Apply()
        {
            var theme = UiTheme.Current;
            if (theme == null || theme.Font == null) return;
            var label = GetComponent<Text>();
            label.font = theme.Font;
            label.fontSize = role switch { UiTextRole.Title => 60, UiTextRole.Emphasis => 48, UiTextRole.Body => 42, _ => 36 };
            label.fontStyle = role == UiTextRole.Title ? FontStyle.Bold : FontStyle.Normal;
            label.resizeTextForBestFit = false;
            label.color = role == UiTextRole.Caption ? theme.MutedInk : theme.Ink;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
    }
}
