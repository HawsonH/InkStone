using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class UiSurfaceStyle : MonoBehaviour
    {
        [SerializeField] private UiSurfaceRole role;
        public void Configure(UiSurfaceRole value) { role = value; Apply(); }
        private void OnEnable() => Apply();
        public void Apply()
        {
            // Surface art belongs to each scene or authored prefab.  This component may
            // configure interaction feedback, but must never replace that serialized art.
            var button = GetComponent<Button>();
            if (button == null) return;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.94f, .97f, .96f);
            colors.pressedColor = new Color(.80f, .88f, .86f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, .42f);
            colors.fadeDuration = .12f;
            button.colors = colors;
        }
    }
}
