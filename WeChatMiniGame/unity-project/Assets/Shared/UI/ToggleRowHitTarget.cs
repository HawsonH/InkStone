using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    /// <summary>Lets an authored settings row toggle its value without adding a second visual control.</summary>
    [DisallowMultipleComponent]
    public sealed class ToggleRowHitTarget : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Toggle toggle;

        public void Configure(Toggle target) => toggle = target;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (toggle != null && toggle.interactable) toggle.isOn = !toggle.isOn;
        }
    }
}
