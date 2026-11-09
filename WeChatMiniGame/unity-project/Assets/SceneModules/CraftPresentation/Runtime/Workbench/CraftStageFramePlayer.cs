using System.Collections;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    public sealed class CraftStageFramePlayer : MonoBehaviour
    {
        [SerializeField] SpriteRenderer frontRenderer;
        [SerializeField] SpriteRenderer backRenderer;
        [SerializeField] float fadeDuration = 0.15f;
        Coroutine _fadeRoutine;

        public Sprite CurrentSprite => frontRenderer != null ? frontRenderer.sprite : null;

        public void Configure(SpriteRenderer front, SpriteRenderer back)
        {
            frontRenderer = front;
            backRenderer = back;
        }

        public void SetImmediate(Sprite sprite)
        {
            if (_fadeRoutine != null)
                StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
            ApplyImmediate(sprite);
        }

        public void TransitionTo(Sprite sprite)
        {
            if (sprite == null || frontRenderer == null)
                return;
            if (frontRenderer.sprite == sprite)
            {
                frontRenderer.enabled = true;
                if (_fadeRoutine == null)
                    frontRenderer.color = Color.white;
                return;
            }
            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }
            // A cancelled fade may have left the front renderer partially transparent.
            // Make the currently displayed frame authoritative before starting the next one.
            frontRenderer.enabled = true;
            frontRenderer.color = Color.white;
            if (backRenderer != null)
                backRenderer.enabled = false;
            _fadeRoutine = StartCoroutine(FadeTo(sprite));
        }

        void ApplyImmediate(Sprite sprite)
        {
            if (frontRenderer == null)
                return;
            frontRenderer.sprite = sprite;
            frontRenderer.color = Color.white;
            frontRenderer.enabled = sprite != null;
            if (backRenderer != null)
                backRenderer.enabled = false;
        }

        IEnumerator FadeTo(Sprite sprite)
        {
            if (backRenderer == null || fadeDuration <= 0f)
            {
                ApplyImmediate(sprite);
                yield break;
            }

            frontRenderer.enabled = true;
            frontRenderer.color = Color.white;
            backRenderer.sprite = frontRenderer.sprite;
            // The authored rear renderer may be a child of the front renderer.
            // Copying local transforms there would apply the stone scale twice.
            backRenderer.transform.SetPositionAndRotation(frontRenderer.transform.position, frontRenderer.transform.rotation);
            var parentScale = backRenderer.transform.parent != null
                ? backRenderer.transform.parent.lossyScale : Vector3.one;
            var frontScale = frontRenderer.transform.lossyScale;
            backRenderer.transform.localScale = new Vector3(
                frontScale.x / parentScale.x, frontScale.y / parentScale.y, frontScale.z / parentScale.z);
            backRenderer.enabled = backRenderer.sprite != null;
            backRenderer.color = Color.white;
            frontRenderer.sprite = sprite;
            frontRenderer.enabled = true;
            var elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / fadeDuration);
                frontRenderer.color = new Color(1f, 1f, 1f, t);
                backRenderer.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }

            frontRenderer.color = Color.white;
            backRenderer.enabled = false;
            backRenderer.sprite = null;
            _fadeRoutine = null;
        }
    }
}
