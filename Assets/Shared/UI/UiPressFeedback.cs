using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class UiPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Coroutine motion;
        private Vector3 restScale;
        private bool captured;
        private void OnEnable() { restScale = transform.localScale; captured = true; }
        public void OnPointerDown(PointerEventData data)
        {
            if (GetComponent<Button>().IsInteractable()) Animate(.98f);
        }
        public void OnPointerUp(PointerEventData data) => Animate(1f);
        public void OnPointerExit(PointerEventData data) => Animate(1f);
        private void Animate(float scale)
        {
            if (!isActiveAndEnabled) return;
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(ScaleTo(restScale * scale));
        }
        private IEnumerator ScaleTo(Vector3 target)
        {
            var initial = transform.localScale;
            for (var time = 0f; time < .10f; time += Time.unscaledDeltaTime)
            {
                transform.localScale = Vector3.Lerp(initial, target, Mathf.Clamp01(time / .10f));
                yield return null;
            }
            transform.localScale = target;
            motion = null;
        }
        private void OnDisable()
        {
            if (motion != null) StopCoroutine(motion);
            motion = null;
            if (captured) transform.localScale = restScale;
        }
    }
}
