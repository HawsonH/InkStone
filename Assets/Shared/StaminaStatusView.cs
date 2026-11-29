using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared
{
    /// <summary>Pure presentation for stamina; scene roots provide snapshots explicitly.</summary>
    public sealed class StaminaStatusView : MonoBehaviour
    {
        [SerializeField] private Text valueText;
        [SerializeField] private Image fillImage;

        public void SetValue(int current, int maximum)
        {
            maximum = Mathf.Max(0, maximum);
            current = Mathf.Clamp(current, 0, maximum);
            if (valueText != null) InkStone.Shared.LocalizedText.Set(valueText, "{0} / {1}", current, maximum);
            if (fillImage != null) fillImage.fillAmount = maximum == 0 ? 0f : (float)current / maximum;
        }
    }
}
