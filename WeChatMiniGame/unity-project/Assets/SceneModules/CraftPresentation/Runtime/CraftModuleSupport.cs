using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.CraftPresentation
{
    public static class CraftContent
    {
        public const DuanStoneKind StoneKind = DuanStoneKind.ZiDuan;
        public const DuanStoneForm StoneForm = DuanStoneForm.SquareSlab;

        public static string ToTemplateId(string designId)
        {
            return designId switch
            {
                "design.plain-rectangle" => "plain",
                "design.cloud-rectangle" => "cloud",
                "design.crane-rectangle" => "crane",
                "design.landscape-rectangle" => "landscape",
                "design.bamboo-rectangle" => "bamboo",
                "design.ancient-jade-bar" => "ancient-jade-bar",
                "design.mist-valley-bar" => "mist-valley-bar",
                "design.mystic-qilin-bar" => "mystic-qilin-bar",
                "design.plum-bar" => "plum-bar",
                "design.plain-heart-bar" => "plain-heart-bar",
                _ => null
            };
        }

        public static string ToDesignId(string templateId)
        {
            return templateId switch
            {
                "plain" => "design.plain-rectangle",
                "cloud" => "design.cloud-rectangle",
                "crane" => "design.crane-rectangle",
                "landscape" => "design.landscape-rectangle",
                "bamboo" => "design.bamboo-rectangle",
                "ancient-jade-bar" => "design.ancient-jade-bar",
                "mist-valley-bar" => "design.mist-valley-bar",
                "mystic-qilin-bar" => "design.mystic-qilin-bar",
                "plum-bar" => "design.plum-bar",
                "plain-heart-bar" => "design.plain-heart-bar",
                _ => null
            };
        }

        public static int Score(float value) => Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);
    }

    public sealed class SceneModuleSession<TRequest, TResult> : IDisposable
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        private readonly SceneId _id;
        private readonly Func<TResult> _cancelled;
        private readonly TaskCompletionSource<TResult> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext _context;
        private CancellationTokenRegistration _registration;

        public SceneModuleSession(SceneId id, Func<TResult> cancelled)
        {
            _id = id;
            _cancelled = cancelled;
        }

        public TRequest Request { get; private set; }
        public Task<TResult> Completion => _completion.Task;

        public void Initialize(SceneModuleContext context)
        {
            if (context == null || context.SceneId != _id)
                throw new ArgumentException("Scene module context does not match this craft scene.");
            _context = context;
        }

        public void Initialize(SceneModuleContext context, TRequest request)
        {
            if (!ReferenceEquals(_context, context))
                throw new InvalidOperationException("Initialize(context) must precede request initialization.");
            Request = request ?? throw new ArgumentNullException(nameof(request));
        }

        public void Start()
        {
            if (_context == null || Request == null)
                throw new InvalidOperationException("Craft scene module has no request.");
            _registration = _context.CancellationToken.Register(() => _completion.TrySetResult(_cancelled()));
        }

        public void Complete(TResult result) => _completion.TrySetResult(result);

        public void Dispose()
        {
            _registration.Dispose();
            _completion.TrySetResult(_cancelled());
        }
    }

    public static class CraftSceneUi
    {
        public static T FindInScene<T>(Component owner) where T : Component
        {
            if (owner == null)
                return null;

            var scene = owner.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            foreach (var root in scene.GetRootGameObjects())
            {
                var result = root.GetComponentInChildren<T>(true);
                if (result != null)
                    return result;
            }

            return null;
        }

        public static void CreateBackButton(Transform parent, Action onBack)
        {
            var authoredButton = FindAuthoredButton(parent, "ReturnButton");
            if (authoredButton != null)
            {
                authoredButton.onClick.AddListener(() => onBack?.Invoke());
                return;
            }

            CreateActionButton(parent, "返回", new Vector2(0f, 1f),
                new Vector2(40f, -80f), onBack);
        }

        private static Button FindAuthoredButton(Transform owner, string name)
        {
            if (owner == null) return null;
            foreach (var root in owner.gameObject.scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<Button>(true))
                {
                    if (candidate.name == name) return candidate;
                }
            }
            return null;
        }

        public static void CreateActionButton(
            Transform parent, string text, Vector2 anchor, Vector2 position, Action callback)
        {
            if (EventSystem.current == null)
            {
                var eventObject = new GameObject("LegacyEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(eventObject, parent.gameObject.scene);
                eventObject.transform.SetParent(parent, false);
                eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var canvasObject = new GameObject("LegacyBackCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasObject, parent.gameObject.scene);
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            var buttonObject = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(190f, 84f);
            buttonObject.GetComponent<Image>().color = new Color(.16f, .12f, .08f, .9f);
            buttonObject.GetComponent<Button>().onClick.AddListener(() => callback?.Invoke());

            var label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(buttonObject.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.font = InkStone.Shared.UI.UiTheme.SharedFont;
            InkStone.Shared.LocalizedText.Set(label, text);
            label.fontSize = 34;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
        }
    }
}
