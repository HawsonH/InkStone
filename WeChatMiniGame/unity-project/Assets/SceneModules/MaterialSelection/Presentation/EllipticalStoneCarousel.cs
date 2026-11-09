using System;
using System.Collections.Generic;
using InkStone.SceneModules.MaterialSelection.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;

namespace InkStone.SceneModules.MaterialSelection
{
    /// <summary>
    /// Presents up to five real inventory instances around a 2.5D uGUI ellipse. It intentionally
    /// contains no inventory or navigation policy; the scene root supplies snapshots and handles
    /// the settled selection.
    /// </summary>
    public sealed class EllipticalStoneCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private EllipticalStoneCarouselItemView[] itemViews;
        [SerializeField, Min(40f)] private float horizontalRadius = 340f;
        [SerializeField, Min(10f)] private float verticalRadius = 104f;
        [SerializeField, Range(.2f, 1f)] private float rearScale = .58f;
        [SerializeField, Range(.05f, 1f)] private float rearAlpha = .62f;
        [SerializeField, Min(80f)] private float pixelsPerStep = 210f;
        [SerializeField, Min(.05f)] private float snapDuration = .22f;
        [SerializeField, Min(.1f)] private float inertiaDeceleration = 6.5f;

        private IReadOnlyList<MaterialSelectionItemSnapshot> _items;
        private Func<MaterialSelectionItemSnapshot, Sprite> _spriteResolver;
        private float _position;
        private float _velocity;
        private float _snapStart;
        private float _snapTarget;
        private float _snapElapsed;
        private bool _dragging;
        private bool _snapping;
        private bool _isInteracting;
        private int _lastSettled = -1;
        private bool _inputEnabled = true;
        private Canvas _canvas;
        private Vector2 lastAreaSize;

        private void LateUpdate()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size == lastAreaSize) return;
            lastAreaSize = size;
            ApplyLayout();
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (enabled) return;
            _dragging = false;
            _velocity = 0f;
            _snapping = false;
            SetInteracting(false);
        }

        public event Action<int> SelectionSettled;
        public event Action<bool> InteractionChanged;

        public int SelectedIndex => _items == null || _items.Count == 0 ? -1 : Normalize(Mathf.RoundToInt(_position));
        public bool IsInteracting => _isInteracting;
        public IReadOnlyList<EllipticalStoneCarouselItemView> ItemViews => itemViews;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            ApplyLayout();
        }

        private void Update()
        {
            if (!_inputEnabled || _items == null || _items.Count == 0 || _dragging) return;

            if (Mathf.Abs(_velocity) > .001f)
            {
                _position += _velocity * Time.unscaledDeltaTime;
                _velocity = Mathf.MoveTowards(_velocity, 0f, inertiaDeceleration * Time.unscaledDeltaTime);
                ApplyLayout();
                if (Mathf.Abs(_velocity) <= .001f) BeginSnap(SelectedIndex);
                return;
            }

            if (!_snapping) return;
            _snapElapsed += Time.unscaledDeltaTime;
            var progress = Mathf.Clamp01(_snapElapsed / snapDuration);
            _position = Mathf.Lerp(_snapStart, _snapTarget, Mathf.SmoothStep(0f, 1f, progress));
            ApplyLayout();
            if (progress < 1f) return;

            _position = _snapTarget;
            _snapping = false;
            SetInteracting(false);
            NotifySettled();
        }

        public void Present(
            IReadOnlyList<MaterialSelectionItemSnapshot> items,
            int focusIndex,
            Func<MaterialSelectionItemSnapshot, Sprite> spriteResolver)
        {
            _items = items;
            _spriteResolver = spriteResolver;
            _velocity = 0f;
            _dragging = false;
            _snapping = false;
            SetInteracting(false);

            if (_items == null || _items.Count == 0)
            {
                Clear();
                return;
            }

            _position = Mathf.Clamp(focusIndex, 0, _items.Count - 1);
            _lastSettled = -1;
            ApplyLayout();
            NotifySettled();
        }

        public void Clear()
        {
            _items = null;
            _spriteResolver = null;
            _lastSettled = -1;
            _velocity = 0f;
            _dragging = false;
            _snapping = false;
            SetInteracting(false);
            if (itemViews == null) return;
            foreach (var view in itemViews)
                if (view != null) view.Hide();
        }

        public void SelectFromItem(int itemIndex)
        {
            if (!_inputEnabled || _items == null || _items.Count == 0 || itemIndex < 0 || itemIndex >= _items.Count || _dragging)
                return;
            BeginSnap(itemIndex);
        }

        public void OnBeginDrag(PointerEventData eventData) => ForwardBeginDrag(eventData);
        public void OnDrag(PointerEventData eventData) => ForwardDrag(eventData);
        public void OnEndDrag(PointerEventData eventData) => ForwardEndDrag(eventData);

        public void ForwardBeginDrag(PointerEventData eventData)
        {
            if (!_inputEnabled || _items == null || _items.Count <= 1) return;
            _dragging = true;
            _snapping = false;
            _velocity = 0f;
            SetInteracting(true);
        }

        public void ForwardDrag(PointerEventData eventData)
        {
            if (!_dragging || _items == null || _items.Count <= 1) return;
            var canvasScale = _canvas != null ? _canvas.scaleFactor : 1f;
            var delta = -eventData.delta.x / Mathf.Max(1f, pixelsPerStep * canvasScale);
            _position += delta;
            _velocity = Mathf.Clamp(delta / Mathf.Max(.001f, Time.unscaledDeltaTime), -8f, 8f);
            ApplyLayout();
        }

        public void ForwardEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            if (Mathf.Abs(_velocity) < .05f) BeginSnap(SelectedIndex);
        }

        private void BeginSnap(int itemIndex)
        {
            if (_items == null || _items.Count == 0) return;
            var normalizedTarget = Normalize(itemIndex);
            var currentNearest = Mathf.RoundToInt(_position);
            var delta = normalizedTarget - Normalize(currentNearest);
            if (delta > _items.Count / 2) delta -= _items.Count;
            if (delta < -_items.Count / 2) delta += _items.Count;
            _snapStart = _position;
            _snapTarget = currentNearest + delta;
            _snapElapsed = 0f;
            _velocity = 0f;
            _snapping = true;
            SetInteracting(true);
        }

        private void NotifySettled()
        {
            var selected = SelectedIndex;
            if (selected == _lastSettled) return;
            _lastSettled = selected;
            SelectionSettled?.Invoke(selected);
        }

        private void SetInteracting(bool value)
        {
            if (_isInteracting == value) return;
            _isInteracting = value;
            InteractionChanged?.Invoke(value);
        }

        private void ApplyLayout()
        {
            if (itemViews == null) return;
            if (_items == null || _items.Count == 0)
            {
                foreach (var view in itemViews)
                    if (view != null) view.Hide();
                return;
            }

            var visibleCount = Mathf.Min(itemViews.Length, Mathf.Min(5, _items.Count));
            var pooled = _items.Count > visibleCount;
            var baseIndex = Mathf.FloorToInt(_position + .5f);
            var pending = new List<VisualState>(visibleCount);
            for (var slot = 0; slot < visibleCount; slot++)
            {
                // Keep each visible item on the same view. Only the hidden rear slot
                // changes identity as an unwrapped five-item window advances.
                var ordinal = pooled ? baseIndex + slot - visibleCount / 2 : slot;
                var itemIndex = Normalize(ordinal);
                var distance = ordinal - _position;
                if (!pooled)
                    distance -= Mathf.Floor((distance + visibleCount * .5f) / visibleCount) * visibleCount;
                var steps = Mathf.Max(2, visibleCount);
                var angle = distance * Mathf.PI * 2f / steps;
                var front = (Mathf.Cos(angle) + 1f) * .5f;
                var viewIndex = pooled ? ((ordinal % visibleCount) + visibleCount) % visibleCount : slot;
                var seamVisibility = pooled ? Mathf.InverseLerp(2.5f, 2.15f, Mathf.Abs(distance)) : 1f;
                pending.Add(new VisualState
                {
                    View = itemViews[viewIndex],
                    ItemIndex = itemIndex,
                    Position = new Vector2(Mathf.Sin(angle) * horizontalRadius, -Mathf.Cos(angle) * verticalRadius) * AreaScale(),
                    Scale = Mathf.Lerp(rearScale, 1f, front) * AreaScale(),
                    Alpha = Mathf.Lerp(rearAlpha, 1f, front) * seamVisibility,
                    Depth = front
                });
            }

            pending.Sort((left, right) => left.Depth.CompareTo(right.Depth));
            for (var sorted = 0; sorted < pending.Count; sorted++)
            {
                var state = pending[sorted];
                state.View.Bind(this, state.ItemIndex, _items[state.ItemIndex], _spriteResolver?.Invoke(_items[state.ItemIndex]));
                state.View.SetVisual(state.Position, state.Scale, state.Alpha, sorted);
            }

            for (var slot = visibleCount; slot < itemViews.Length; slot++)
                if (itemViews[slot] != null) itemViews[slot].Hide();
        }

        private int Normalize(int index)
        {
            if (_items == null || _items.Count == 0) return -1;
            var normalized = index % _items.Count;
            return normalized < 0 ? normalized + _items.Count : normalized;
        }

        private float AreaScale()
        {
            var size = ((RectTransform)transform).rect.size;
            var stoneSize = itemViews != null && itemViews.Length > 0 && itemViews[0] != null
                ? itemViews[0].VisibleContentSize : new Vector2(420f, 500f);
            return Mathf.Min(1f, Mathf.Max(.1f, size.x / (horizontalRadius * 2f + stoneSize.x)),
                Mathf.Max(.1f, size.y / (verticalRadius * 2f + stoneSize.y)));
        }

        private struct VisualState
        {
            public EllipticalStoneCarouselItemView View;
            public int ItemIndex;
            public Vector2 Position;
            public float Scale;
            public float Alpha;
            public float Depth;
        }
    }
}
