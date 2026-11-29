using UnityEngine;
using UnityEngine.EventSystems;

namespace InkStone.SceneModules.PolishingWaxing
{
    /// <summary>把刮除区域的指针事件转发给场景根节点。</summary>
    public sealed class ScratchSurfaceEventForwarder : MonoBehaviour,
        IPointerDownHandler,
        IDragHandler,
        IPointerUpHandler
    {
        [SerializeField] private SequentialScratchSceneRoot controller;

        public void Bind(SequentialScratchSceneRoot target)
        {
            controller = target;
        }

        public void OnPointerDown(PointerEventData eventData) => controller?.OnPointerDown(eventData);
        public void OnDrag(PointerEventData eventData) => controller?.OnDrag(eventData);
        public void OnPointerUp(PointerEventData eventData) => controller?.OnPointerUp(eventData);
    }
}
