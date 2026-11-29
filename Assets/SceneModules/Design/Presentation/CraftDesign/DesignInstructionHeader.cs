using InkStone.SceneModules.Contracts.Common;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Design
{
    /// <summary>Renders selected design information and keeps resource errors separate from it.</summary>
    public sealed class DesignInstructionHeader : MonoBehaviour
    {
        [SerializeField] Text informationText;
        [SerializeField] Text feedbackText;

        public void Configure(Text information, Text feedback)
        {
            informationText = information != null ? information : informationText;
            feedbackText = feedback != null ? feedback : feedbackText;
        }

        public void Present(DesignOptionSnapshot option, StoneSnapshot stone)
        {
            if (informationText == null || option == null || stone == null)
                return;

            InkStone.Shared.LocalizedText.Set(informationText, "{0}\n{1}\n石料：{2} · {3} · {4}",
                option.DisplayName, option.Description, stone.MaterialDisplayName, stone.ShapeDisplayName, stone.GradeDisplayName);
            ClearFeedback();
        }

        public void ShowFeedback(string message)
        {
            if (feedbackText == null)
                return;

            InkStone.Shared.LocalizedText.Set(feedbackText, message ?? string.Empty);
            feedbackText.gameObject.SetActive(!string.IsNullOrWhiteSpace(feedbackText.text));
        }

        public void ClearFeedback()
        {
            if (feedbackText == null)
                return;

            InkStone.Shared.LocalizedText.Set(feedbackText, string.Empty);
            feedbackText.gameObject.SetActive(false);
        }
    }
}
