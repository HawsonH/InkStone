using InkStone.Global.Contracts.Feedback;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InkStone.Feedback
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class FeedbackButtonSound : MonoBehaviour, ISceneFeedbackReceiver, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        private ISceneFeedback _feedback = NullSceneFeedback.Instance;
        private Button _button;
        private bool _clickAllowed;
        public void BindFeedback(ISceneFeedback feedback) => _feedback = feedback ?? NullSceneFeedback.Instance;
        private void Awake()
        {
            _button = GetComponent<Button>();
        }
        public void OnPointerDown(PointerEventData eventData) =>
            _clickAllowed = eventData.button == PointerEventData.InputButton.Left && _button.IsInteractable();
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_clickAllowed && eventData.button == PointerEventData.InputButton.Left) _feedback.Play(FeedbackCue.Button);
            _clickAllowed = false;
        }
        public void OnSubmit(BaseEventData eventData)
        {
            if (_button.IsInteractable()) _feedback.Play(FeedbackCue.Button);
        }
        private void OnDisable() => _clickAllowed = false;
    }
}
