using UnityEngine;
using UnityEngine.InputSystem;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    [ExecuteAlways]
    public sealed class CarvingScoreUI : MonoBehaviour
    {
        [SerializeField] Transform confirmButtonRoot;
        [SerializeField] SpriteRenderer confirmButtonRenderer;
        [SerializeField] Transform fillRoot;
        [SerializeField] TextMesh scoreLabel;
        [SerializeField] Camera targetCamera;
        [SerializeField] float barScreenY = 0.12f;
        [SerializeField] float confirmScreenY = 0.08f;
        [SerializeField] float confirmWorldWidth = 3.2f;
        [SerializeField] bool showLayoutInEditor = true;

        System.Action _onConfirm;
        bool _confirmVisible;

        void Awake()
        {
            AutoBind();
            HideConfirm();
        }

        void AutoBind()
        {
            if (confirmButtonRoot == null)
            {
                var button = GameObject.Find("ConfirmButton");
                if (button != null)
                {
                    confirmButtonRoot = button.transform;
                    confirmButtonRenderer = button.GetComponent<SpriteRenderer>();
                }
            }

            if (fillRoot == null)
            {
                var fill = GameObject.Find("BarFill");
                if (fill != null)
                    fillRoot = fill.transform;
            }

            if (scoreLabel == null)
            {
                var label = GameObject.Find("ScoreLabel");
                if (label != null)
                    scoreLabel = label.GetComponent<TextMesh>();
            }

            if (targetCamera == null)
                targetCamera = Camera.main;
        }

        void OnEnable()
        {
            if (!Application.isPlaying && showLayoutInEditor)
                ApplyLayout();
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                if (showLayoutInEditor)
                    ApplyLayout();
                return;
            }

            if (!_confirmVisible)
                return;

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            if (!TryGetPointerWorldPoint(out var worldPoint))
                return;

            if (ContainsSprite(confirmButtonRenderer, worldPoint))
                _onConfirm?.Invoke();
        }

        public void SetProgress(float coverage, float accuracy)
        {
            ApplyLayout();
            if (fillRoot != null)
            {
                var t = Mathf.Clamp01(coverage);
                fillRoot.localScale = new Vector3(Mathf.Max(0.02f, t), 1f, 1f);
            }

            if (scoreLabel != null)
                InkStone.Shared.LocalizedText.Set(scoreLabel, "准度 {0}", Mathf.RoundToInt(accuracy));
        }

        public void ShowConfirm(System.Action onConfirm)
        {
            _onConfirm = onConfirm;
            _confirmVisible = true;
            if (confirmButtonRoot != null)
                confirmButtonRoot.gameObject.SetActive(true);
            ApplyLayout();
        }

        public void HideConfirm()
        {
            _confirmVisible = false;
            _onConfirm = null;
            if (confirmButtonRoot != null)
                confirmButtonRoot.gameObject.SetActive(false);
        }

        void ApplyLayout()
        {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || !cam.orthographic)
                return;

            var halfHeight = cam.orthographicSize;
            var camPos = cam.transform.position;
            var barY = -halfHeight + halfHeight * 2f * barScreenY;
            if (fillRoot != null && fillRoot.parent != null)
                fillRoot.parent.position = new Vector3(camPos.x, camPos.y + barY, 0f);

            if (scoreLabel != null)
                scoreLabel.transform.position = new Vector3(camPos.x, camPos.y + barY + 0.55f, 0f);

            if (confirmButtonRoot != null)
            {
                var y = -halfHeight + halfHeight * 2f * confirmScreenY;
                confirmButtonRoot.position = new Vector3(camPos.x, camPos.y + y, 0f);
                ScaleToWorldWidth(confirmButtonRenderer, confirmWorldWidth);
            }
        }

        static void ScaleToWorldWidth(SpriteRenderer renderer, float worldWidth)
        {
            if (renderer == null || renderer.sprite == null)
                return;

            var spriteWidth = renderer.sprite.bounds.size.x;
            if (spriteWidth <= 0f)
                return;

            var scale = worldWidth / spriteWidth;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        static bool ContainsSprite(SpriteRenderer renderer, Vector2 worldPoint)
        {
            if (renderer == null || renderer.sprite == null)
                return false;

            var bounds = renderer.bounds;
            return bounds.Contains(new Vector3(worldPoint.x, worldPoint.y, bounds.center.z));
        }

        bool TryGetPointerWorldPoint(out Vector2 worldPoint)
        {
            worldPoint = default;
            var cam = targetCamera != null ? targetCamera : Camera.main;
            var pointer = Pointer.current;
            if (cam == null || pointer == null)
                return false;

            var screen = pointer.position.ReadValue();
            var world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            worldPoint = world;
            return true;
        }
    }
}
