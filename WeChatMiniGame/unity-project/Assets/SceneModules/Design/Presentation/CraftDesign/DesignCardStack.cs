using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    /// <summary>最多显示四张的循环设计卡牌栈，负责输入与选中模板状态。</summary>
    public sealed partial class DesignCardStack : MonoBehaviour
    {
        [Header("Card Source")]
        [SerializeField] DesignDrawingSheet cardPrefab;
        [SerializeField] Sprite paperSprite;
        [SerializeField] Camera inputCamera;

        [Header("Layout")]
        [SerializeField] Vector3 frontCardLocalPosition = new Vector3(-0.6f, 0.65f, 0f);
        [SerializeField] Vector2 stackOffset = new Vector2(0.52f, -0.3f);
        [SerializeField, Min(0.1f)] float paperWorldWidth = 6.4f;
        [SerializeField, Range(1, 5)] int maximumVisibleCards = 5;
        [SerializeField] int frontPaperSortingOrder = 20;
        [SerializeField, Range(0f, 4f)] float rearCardBlurSize = 1.35f;
        [SerializeField, Range(0f, 1f)] float rearCardOpacityFalloff = 0.15f;
        [SerializeField, Range(0f, 1f)] float minimumRearCardOpacity = 0.6f;

        [Header("Swipe")]
        [SerializeField, Min(0.1f)] float swipeThreshold = 0.75f;
        [SerializeField, Min(0.01f)] float directionActivationDistance = 0.08f;
        [SerializeField, Min(0.01f)] float postThresholdResistanceDistance = 0.9f;
        [SerializeField, Min(0.01f)] float velocitySmoothing = 18f;
        [SerializeField, Min(0.01f)] float flickVelocityThreshold = 2.5f;
        [SerializeField, Min(0.01f)] float flyVelocityMultiplier = 1.25f;
        [SerializeField, Min(0.01f)] float minimumFlySpeed = 12f;
        [SerializeField, Min(0.01f)] float maximumFlySpeed = 28f;
        [SerializeField, Min(0.01f)] float returnSmoothTime = 0.12f;
        [SerializeField, Min(0.01f)] float maximumReturnDuration = 0.35f;
        [SerializeField, Min(0.01f)] float cardAdvanceDuration = 0.28f;
        [SerializeField, Min(0.01f)] float recycledCardAppearDuration = 0.48f;
        [SerializeField, Min(0f)] float exitMargin = 0.2f;

        [Header("Orbit Presentation")]
        [SerializeField] Vector3 orbitCenterLocalPosition = new Vector3(-0.6f, 1.5f, 0f);
        [SerializeField, Min(0.1f)] float orbitHorizontalRadius = 3f;
        [SerializeField, Min(0.05f)] float orbitVerticalRadius = 1.2f;
        [SerializeField, Range(0.2f, 1f)] float orbitRearScale = 0.58f;
        [SerializeField, Range(0.1f, 1f)] float orbitRearOpacity = 0.62f;
        [SerializeField, Min(0.1f)] float visibleContentWidth = 5.75f;
        [SerializeField, Min(0.1f)] float visibleContentHeight = 6.1f;
        [SerializeField, Min(0.1f)] float orbitWorldUnitsPerStep = 2.1f;
        [SerializeField, Min(0.1f)] float orbitInertiaDeceleration = 6.5f;
        [SerializeField, Min(0.05f)] float orbitSnapDuration = 0.22f;

        readonly List<DesignDrawingSheet> _cards = new List<DesignDrawingSheet>();
        readonly List<DuanInkstoneTemplateEntry> _templates = new List<DuanInkstoneTemplateEntry>();
        readonly Dictionary<DesignDrawingSheet, int> _orbitTemplateIndices = new Dictionary<DesignDrawingSheet, int>();
        readonly DesignCardSwipeVelocityTracker _velocityTracker = new DesignCardSwipeVelocityTracker();

        int _selectedIndex = -1;
        int _dragFingerDirection;
        bool _isDragging;
        bool _isAnimating;
        bool _inputEnabled = true;
        Vector2 _pressWorldPosition;

        float _orbitPosition;
        float _orbitVelocity;
        float _orbitSnapStart;
        float _orbitSnapTarget;
        float _orbitSnapElapsed;
        bool _orbitDragging;
        bool _orbitSnapping;
        bool _isInteracting;
        int _lastSettledIndex = -1;

        public int SelectedIndex => _selectedIndex;
        public bool IsAnimating => _isAnimating;
        public bool IsInteracting => _isInteracting;
        public int VisibleCardCount => Mathf.Min(maximumVisibleCards, _templates.Count);
        public DuanInkstoneTemplateEntry SelectedTemplate =>
            _selectedIndex >= 0 && _selectedIndex < _templates.Count ? _templates[_selectedIndex] : default;
        public event Action<int> SelectionChanged;
        public event Action<bool> InteractionChanged;

        void Awake()
        {
            CollectExistingCards();
        }

        void Update()
        {
            if (!Application.isPlaying || !_inputEnabled || Time.timeScale <= 0f)
                return;

            UpdateOrbitMotion();
            HandleOrbitInput();
        }

        void OnDisable()
        {
            StopAllCoroutines();
            _isDragging = false;
            _isAnimating = false;
            _orbitDragging = false;
            _orbitSnapping = false;
            _orbitVelocity = 0f;
            SetInteracting(false);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            maximumVisibleCards = Mathf.Clamp(maximumVisibleCards, 1, 5);
            swipeThreshold = Mathf.Max(0.1f, swipeThreshold);
            directionActivationDistance = Mathf.Max(0.01f, directionActivationDistance);
            postThresholdResistanceDistance = Mathf.Max(0.01f, postThresholdResistanceDistance);
            minimumFlySpeed = Mathf.Max(0.01f, minimumFlySpeed);
            maximumFlySpeed = Mathf.Max(minimumFlySpeed, maximumFlySpeed);
            cardAdvanceDuration = Mathf.Max(0.01f, cardAdvanceDuration);
            recycledCardAppearDuration = Mathf.Max(0.01f, recycledCardAppearDuration);
            rearCardOpacityFalloff = Mathf.Clamp01(rearCardOpacityFalloff);
            minimumRearCardOpacity = Mathf.Clamp01(minimumRearCardOpacity);
            orbitHorizontalRadius = Mathf.Max(0.1f, orbitHorizontalRadius);
            orbitVerticalRadius = Mathf.Max(0.05f, orbitVerticalRadius);
            orbitRearScale = Mathf.Clamp(orbitRearScale, 0.2f, 1f);
            orbitRearOpacity = Mathf.Clamp01(orbitRearOpacity);
            visibleContentWidth = Mathf.Max(0.1f, visibleContentWidth);
            visibleContentHeight = Mathf.Max(0.1f, visibleContentHeight);
            orbitWorldUnitsPerStep = Mathf.Max(0.1f, orbitWorldUnitsPerStep);
            orbitInertiaDeceleration = Mathf.Max(0.1f, orbitInertiaDeceleration);
            orbitSnapDuration = Mathf.Max(0.05f, orbitSnapDuration);
        }
#endif

        public void SetTemplates(IReadOnlyList<DuanInkstoneTemplateEntry> templates, Sprite paper, int selectedIndex = 0)
        {
            StopAllCoroutines();
            _isDragging = false;
            _isAnimating = false;
            _dragFingerDirection = 0;
            _orbitDragging = false;
            _orbitSnapping = false;
            _orbitVelocity = 0f;
            SetInteracting(false);
            _templates.Clear();
            if (templates != null)
            {
                for (var i = 0; i < templates.Count; i++)
                    _templates.Add(templates[i]);
            }

            if (paper != null)
                paperSprite = paper;

            _selectedIndex = _templates.Count == 0 ? -1 : WrapIndex(selectedIndex);
            _orbitPosition = _selectedIndex < 0 ? 0f : _selectedIndex;
            _lastSettledIndex = -1;
            CollectExistingCards();
            EnsureCardPool();
            ApplyCardLayout();
            NotifyOrbitSelectionSettled();
        }

        public void SelectIndex(int index, bool notify = true)
        {
            if (_templates.Count == 0)
                return;

            _selectedIndex = WrapIndex(index);
            _orbitPosition = _selectedIndex;
            _orbitVelocity = 0f;
            _orbitDragging = false;
            _orbitSnapping = false;
            SetInteracting(false);
            _dragFingerDirection = 0;
            ApplyCardLayout();
            if (notify)
                SelectionChanged?.Invoke(_selectedIndex);
        }

        public void Configure(DesignDrawingSheet prefab, Sprite paper, Camera camera)
        {
            cardPrefab = prefab != null ? prefab : cardPrefab;
            paperSprite = paper != null ? paper : paperSprite;
            inputCamera = camera != null ? camera : inputCamera;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                _isDragging = false;
                _dragFingerDirection = 0;
                _orbitDragging = false;
                _orbitSnapping = false;
                _orbitVelocity = 0f;
                if (_selectedIndex >= 0)
                    _orbitPosition = _selectedIndex;
                ApplyCardLayout();
                SetInteracting(false);
                NotifyOrbitSelectionSettled();
            }
        }

        void HandleSwipe()
        {
            if (_templates.Count <= 1)
                return;

            var pointer = Pointer.current;
            if (pointer == null)
                return;

            if (pointer.press.wasPressedThisFrame)
                TryBeginDrag(pointer.position.ReadValue());
            else if (_isDragging && pointer.press.isPressed)
                ContinueDrag(pointer.position.ReadValue());
            else if (_isDragging && pointer.press.wasReleasedThisFrame)
                EndDrag(pointer.position.ReadValue());
        }

        void TryBeginDrag(Vector2 screenPosition)
        {
            if (!TryGetWorldPoint(screenPosition, out var worldPosition) || !ContainsFrontCard(worldPosition))
                return;

            _isDragging = true;
            _dragFingerDirection = 0;
            _pressWorldPosition = worldPosition;
            _velocityTracker.Begin(worldPosition, Time.unscaledTime);
        }

        void ContinueDrag(Vector2 screenPosition)
        {
            if (!TryGetWorldPoint(screenPosition, out var worldPosition))
                return;

            _velocityTracker.Sample(worldPosition, Time.unscaledTime, velocitySmoothing);
            var rawDelta = worldPosition - _pressWorldPosition;
            UpdateDragDirection(rawDelta.x);
            ApplyDragLayout(rawDelta.x);
        }

        void EndDrag(Vector2 screenPosition)
        {
            _isDragging = false;
            if (!TryGetWorldPoint(screenPosition, out var worldPosition))
            {
                StartReturnAnimation();
                return;
            }

            _velocityTracker.Sample(worldPosition, Time.unscaledTime, velocitySmoothing);
            var displacement = worldPosition - _pressWorldPosition;
            if (!DesignCardSwipeMotion.TryGetCommitFingerDirection(
                    displacement,
                    _velocityTracker.Velocity,
                    swipeThreshold,
                    flickVelocityThreshold,
                    out var fingerDirection))
            {
                StartReturnAnimation();
                return;
            }

            PrepareDirectionalCards(fingerDirection);
            var flySpeed = DesignCardSwipeMotion.ResolveFlySpeed(
                _velocityTracker.Velocity.x,
                flyVelocityMultiplier,
                minimumFlySpeed,
                maximumFlySpeed);
            _isAnimating = true;
            StartCoroutine(AnimateSwitch(fingerDirection, flySpeed));
        }

        void UpdateDragDirection(float horizontalDelta)
        {
            if (Mathf.Abs(horizontalDelta) < directionActivationDistance)
                return;

            var fingerDirection = horizontalDelta < 0f ? -1 : 1;
            if (fingerDirection != _dragFingerDirection)
                PrepareDirectionalCards(fingerDirection);
        }

        void StartReturnAnimation()
        {
            _isAnimating = true;
            StartCoroutine(AnimateBack());
        }

        bool TryGetWorldPoint(Vector2 screenPoint, out Vector2 worldPoint)
        {
            worldPoint = default;
            var cameraToUse = GetInputCamera();
            if (cameraToUse == null)
                return false;

            var ray = cameraToUse.ScreenPointToRay(screenPoint);
            var plane = new Plane(Vector3.forward, transform.position);
            if (!plane.Raycast(ray, out var distance))
                return false;

            worldPoint = ray.GetPoint(distance);
            return true;
        }

        bool ContainsFrontCard(Vector2 worldPoint)
        {
            if (_cards.Count == 0 || _cards[0] == null)
                return false;

            var paper = _cards[0].PaperRenderer;
            if (paper == null || !paper.enabled || paper.sprite == null)
                return false;

            var bounds = paper.bounds;
            return bounds.Contains(new Vector3(worldPoint.x, worldPoint.y, bounds.center.z));
        }

        Camera GetInputCamera()
        {
            return inputCamera != null ? inputCamera : Camera.main;
        }

        int SelectionDeltaForFinger(int fingerDirection)
        {
            return fingerDirection < 0 ? 1 : -1;
        }

        int WrapIndex(int index)
        {
            if (_templates.Count == 0)
                return -1;

            var wrapped = index % _templates.Count;
            return wrapped < 0 ? wrapped + _templates.Count : wrapped;
        }
    }
}
