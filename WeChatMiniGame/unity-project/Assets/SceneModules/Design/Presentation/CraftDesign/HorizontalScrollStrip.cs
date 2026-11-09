using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
using UnityEditor;
#endif

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    /// <summary>
    /// 可复用的世界空间横向单行滚动选择栏（卡片预制体 + 拖拽吸附）。
    /// </summary>
    [ExecuteAlways]
    public sealed class HorizontalScrollStrip : MonoBehaviour
    {
        [Serializable]
        public struct ItemVisual
        {
            public Sprite thumbnail;
            public string label;
        }

        [Header("布局")]
        [SerializeField] Transform trackRoot;
        [SerializeField] Transform contentRoot;
        [SerializeField] SpriteRenderer trackRenderer;
        [SerializeField] Camera targetCamera;
        [SerializeField] [Range(0f, 1f)] float screenY = 0.875f;
        [SerializeField] float trackWorldWidth = 9.6f;
        [SerializeField] float trackWorldHeight = 2.1f;
        [SerializeField] float itemWorldSize = 1.75f;
        [SerializeField] float itemSpacing = 0.22f;
        [SerializeField] float trackInnerPadding = 0.12f;
        [SerializeField] float scrollDamping = 10f;
        [SerializeField] float tapDragThreshold = 0.12f;

        [Header("卡片")]
        [SerializeField] DesignTemplateCard cardPrefab;
        [SerializeField] Sprite selectedFrameSprite;
        [SerializeField] float selectedFramePadding = 0.1f;
        [SerializeField] Color selectedFrameColor = new Color(1f, 0.82f, 0.22f, 1f);
        [SerializeField] Color unselectedItemColor = new Color(0.72f, 0.72f, 0.72f, 1f);

        [Header("预览")]
        [SerializeField] bool showLayoutInEditor = true;
        [SerializeField] DuanInkstoneTemplateTable editorPreviewTable;

        readonly List<DesignTemplateCard> _cards = new();
        readonly List<ItemVisual> _items = new();

        float _contentOffset;
        float _dragStartOffset;
        float _dragStartPointerX;
        float _pointerDragDistance;
        Vector2 _pressWorldPoint;
        bool _dragging;
        int _selectedIndex = -1;

        public int SelectedIndex => _selectedIndex;
        public event Action<int> SelectionChanged;

        void OnEnable()
        {
            ApplyTrackLayout();
        }

        void OnValidate()
        {
            if (!showLayoutInEditor)
                return;

            ApplyTrackLayout();
            ApplyEditorPreview();
            RefreshItemLayout();
            RefreshSelectionVisuals();
        }

        void LateUpdate()
        {
            if (Application.isPlaying || !showLayoutInEditor)
                return;

            ApplyTrackLayout();
            ApplyEditorPreview();
            RefreshItemLayout();
            RefreshSelectionVisuals();
        }

        void Update()
        {
            if (!Application.isPlaying)
                return;

            HandlePointer();
            ApplyInertia();
            RefreshSelectionVisuals();
        }

        void Reset()
        {
            trackRoot = transform.Find("Track");
            contentRoot = trackRoot != null ? trackRoot.Find("Content") : transform.Find("Content");
            if (trackRoot != null)
                trackRenderer = trackRoot.GetComponent<SpriteRenderer>();
        }

        public void SetItems(IReadOnlyList<ItemVisual> items, int selectedIndex = 0)
        {
            _items.Clear();
            if (items != null)
                _items.AddRange(items);

            EnsureCards();
            ApplyTrackLayout();
            SelectIndex(Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, _items.Count - 1)), false);
            CenterOnSelected(false);
            RefreshItemLayout();
            RefreshSelectionVisuals();
        }

        public void SelectIndex(int index, bool invokeEvent = true)
        {
            if (_items.Count == 0)
            {
                _selectedIndex = -1;
                return;
            }

            index = Mathf.Clamp(index, 0, _items.Count - 1);
            if (_selectedIndex == index)
                return;

            _selectedIndex = index;
            RefreshSelectionVisuals();
            if (invokeEvent)
                SelectionChanged?.Invoke(_selectedIndex);
        }

        public void ApplyTrackLayout()
        {
            var cam = ResolveCamera();
            if (cam == null || !cam.orthographic)
                return;

            var halfHeight = cam.orthographicSize;
            var camPos = cam.transform.position;
            var y = -halfHeight + halfHeight * 2f * screenY;
            transform.position = new Vector3(camPos.x, camPos.y + y, 0f);

            if (trackRoot != null)
                trackRoot.localPosition = Vector3.zero;

            if (trackRenderer != null && trackRenderer.sprite != null)
            {
                trackRenderer.sortingOrder = 10;
                trackRenderer.maskInteraction = SpriteMaskInteraction.None;
                var spriteSize = trackRenderer.sprite.bounds.size;
                var sx = trackWorldWidth / Mathf.Max(spriteSize.x, 0.001f);
                var sy = trackWorldHeight / Mathf.Max(spriteSize.y, 0.001f);
                trackRenderer.transform.localScale = new Vector3(sx, sy, 1f);
                EnsureTrackMask();
            }

            EnsureContentAlignedWithTrack();
        }

        void EnsureContentAlignedWithTrack()
        {
            if (contentRoot == null || trackRoot == null)
                return;

            if (contentRoot.parent != trackRoot)
                contentRoot.SetParent(trackRoot, false);

            contentRoot.localRotation = Quaternion.identity;
            ApplyContentInverseScale();
            RefreshItemLayout();
        }

        void ApplyContentInverseScale()
        {
            if (contentRoot == null || trackRoot == null)
                return;

            var scale = trackRoot.localScale;
            contentRoot.localScale = new Vector3(
                1f / Mathf.Max(scale.x, 0.001f),
                1f / Mathf.Max(scale.y, 0.001f),
                1f);
        }

        void EnsureTrackMask()
        {
            if (trackRoot == null || trackRenderer == null || trackRenderer.sprite == null)
                return;

            var mask = trackRoot.GetComponent<SpriteMask>();
            if (mask == null)
                mask = trackRoot.gameObject.AddComponent<SpriteMask>();

            mask.sprite = trackRenderer.sprite;
            mask.alphaCutoff = 0.01f;
            mask.isCustomRangeActive = true;
            mask.frontSortingLayerID = trackRenderer.sortingLayerID;
            mask.backSortingLayerID = trackRenderer.sortingLayerID;
            mask.backSortingOrder = trackRenderer.sortingOrder;
            mask.frontSortingOrder = trackRenderer.sortingOrder + 3;
        }

        float GetEffectiveItemSize()
        {
            return Mathf.Min(itemWorldSize, Mathf.Max(0.1f, trackWorldHeight - trackInnerPadding));
        }

        float GetEffectiveFrameSize()
        {
            return Mathf.Min(
                GetEffectiveItemSize() + selectedFramePadding,
                Mathf.Max(0.1f, trackWorldHeight - trackInnerPadding * 0.5f));
        }

        void ApplyEditorPreview()
        {
            if (Application.isPlaying || editorPreviewTable == null)
                return;

            var count = editorPreviewTable.Count;
            if (count <= 0)
                return;

            var items = new ItemVisual[count];
            for (var i = 0; i < count; i++)
            {
                if (!editorPreviewTable.TryGet(i, out var entry))
                    continue;

                items[i] = new ItemVisual
                {
                    thumbnail = entry.thumbnail,
                    label = entry.displayName,
                };
            }

            _items.Clear();
            _items.AddRange(items);
            EnsureCards();
            if (_selectedIndex < 0 || _selectedIndex >= _items.Count)
                _selectedIndex = 0;

            CenterOnSelected(true);
        }

        void HandlePointer()
        {
            var pointer = Pointer.current;
            if (pointer == null || contentRoot == null)
                return;

            if (pointer.press.wasPressedThisFrame && TryGetPointerWorldPoint(out var pressPoint) && ContainsTrack(pressPoint))
            {
                _dragging = true;
                _dragStartOffset = _contentOffset;
                _dragStartPointerX = pressPoint.x;
                _pressWorldPoint = pressPoint;
                _pointerDragDistance = 0f;
                return;
            }

            if (_dragging && pointer.press.isPressed && TryGetPointerWorldPoint(out var dragPoint))
            {
                _pointerDragDistance = Mathf.Max(_pointerDragDistance, Mathf.Abs(dragPoint.x - _pressWorldPoint.x));
                if (_pointerDragDistance < tapDragThreshold)
                    return;

                _contentOffset = _dragStartOffset + (dragPoint.x - _dragStartPointerX);
                ClampOffset();
                RefreshItemLayout();
                return;
            }

            if (_dragging && pointer.press.wasReleasedThisFrame)
            {
                _dragging = false;
                if (_pointerDragDistance < tapDragThreshold)
                    TrySelectItemAtPoint(_pressWorldPoint);
                else
                    SnapToNearest();
            }
        }

        void TrySelectItemAtPoint(Vector2 worldPoint)
        {
            var index = GetItemIndexAtWorldPoint(worldPoint);
            if (index >= 0)
            {
                SelectIndex(index);
                CenterOnSelected(true);
                return;
            }

            SnapToNearest();
        }

        int GetItemIndexAtWorldPoint(Vector2 worldPoint)
        {
            var bestIndex = -1;
            var bestDistance = float.MaxValue;
            var hitRadius = GetEffectiveItemSize() * 0.55f;

            for (var i = 0; i < _items.Count && i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card == null || !card.gameObject.activeInHierarchy)
                    continue;

                var renderer = card.ThumbnailRenderer;
                if (renderer == null)
                    continue;

                var center = (Vector2)renderer.bounds.center;
                var distance = Vector2.Distance(worldPoint, center);
                if (distance > hitRadius || distance >= bestDistance)
                    continue;

                bestDistance = distance;
                bestIndex = i;
            }

            return bestIndex;
        }

        void ApplyInertia()
        {
            if (_dragging || _items.Count == 0)
                return;

            var target = GetContentOffsetForSelection();
            _contentOffset = Mathf.Lerp(_contentOffset, target, Time.deltaTime * scrollDamping);
            RefreshItemLayout();
        }

        void SnapToNearest()
        {
            if (_items.Count == 0)
                return;

            var bestIndex = 0;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < _items.Count; i++)
            {
                var itemX = GetItemLocalX(i) + _contentOffset;
                var distance = Mathf.Abs(itemX);
                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                bestIndex = i;
            }

            SelectIndex(bestIndex);
            CenterOnSelected(true);
        }

        void CenterOnSelected(bool immediate)
        {
            var target = GetContentOffsetForSelection();
            _contentOffset = immediate ? target : _contentOffset;
            ClampOffset();
            RefreshItemLayout();
        }

        float GetContentOffsetForSelection()
        {
            if (_selectedIndex < 0 || AllItemsFitInTrack())
                return 0f;

            return -GetItemLocalX(_selectedIndex);
        }

        bool AllItemsFitInTrack()
        {
            if (_items.Count == 0)
                return true;

            var itemSize = GetEffectiveItemSize();
            var totalWidth = _items.Count * itemSize + (_items.Count - 1) * itemSpacing;
            return totalWidth <= trackWorldWidth - trackInnerPadding * 2f;
        }

        float GetItemLocalX(int index)
        {
            var itemSize = GetEffectiveItemSize();
            var totalWidth = _items.Count * itemSize + (_items.Count - 1) * itemSpacing;
            var startX = -totalWidth * 0.5f + itemSize * 0.5f;
            return startX + index * (itemSize + itemSpacing);
        }

        void EnsureCards()
        {
            if (contentRoot == null)
                return;

            if (_cards.Count == 0)
                CollectExistingCards();

            while (_cards.Count < _items.Count)
            {
                var index = _cards.Count;
                var card = CreateCard(index);
                if (card == null)
                    break;
                _cards.Add(card);
            }

            for (var i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] != null)
                    _cards[i].gameObject.SetActive(i < _items.Count);
            }

            var itemSize = GetEffectiveItemSize();
            var frameSize = GetEffectiveFrameSize();
            for (var i = 0; i < _items.Count && i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card == null)
                    continue;

                card.ApplyItem(_items[i].thumbnail, selectedFrameSprite, itemSize, frameSize);
            }
        }

        void CollectExistingCards()
        {
            for (var i = 0; i < contentRoot.childCount; i++)
            {
                var child = contentRoot.GetChild(i);
                var card = child.GetComponent<DesignTemplateCard>();
                if (card == null)
                    continue;

                card.AutoBind();
                _cards.Add(card);
            }

            _cards.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        DesignTemplateCard CreateCard(int index)
        {
            DesignTemplateCard card = null;
            if (cardPrefab != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    var instance = PrefabUtility.InstantiatePrefab(cardPrefab, contentRoot) as DesignTemplateCard;
                    card = instance;
                }
                else
#endif
                {
                    card = Instantiate(cardPrefab, contentRoot);
                }
            }

            if (card == null)
            {
                var go = new GameObject($"Item_{index}");
                go.transform.SetParent(contentRoot, false);
                card = go.AddComponent<DesignTemplateCard>();

                var thumbGo = new GameObject("Thumbnail");
                thumbGo.transform.SetParent(go.transform, false);
                thumbGo.AddComponent<SpriteRenderer>();

                var frameGo = new GameObject("Frame");
                frameGo.transform.SetParent(go.transform, false);
                frameGo.AddComponent<SpriteRenderer>();

                card.AutoBind();
            }

            card.name = $"Item_{index}";
            card.transform.localPosition = Vector3.zero;
            card.transform.localRotation = Quaternion.identity;
            card.transform.localScale = Vector3.one;
            return card;
        }

        void RefreshItemLayout()
        {
            if (contentRoot == null)
                return;

            contentRoot.localPosition = new Vector3(_contentOffset, 0f, -0.02f);

            for (var i = 0; i < _items.Count && i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card == null)
                    continue;

                card.transform.localPosition = new Vector3(GetItemLocalX(i), 0f, 0f);
            }
        }

        void RefreshSelectionVisuals()
        {
            for (var i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card == null || !card.gameObject.activeInHierarchy)
                    continue;

                card.SetSelected(i == _selectedIndex, selectedFrameColor, unselectedItemColor);
            }
        }

        void ClampOffset()
        {
            if (_items.Count == 0)
            {
                _contentOffset = 0f;
                return;
            }

            var trackHalf = trackWorldWidth * 0.5f;
            var itemHalf = GetEffectiveFrameSize() * 0.5f;
            var minOffset = -trackHalf + itemHalf - GetItemLocalX(_items.Count - 1);
            var maxOffset = trackHalf - itemHalf - GetItemLocalX(0);

            if (minOffset > maxOffset)
                _contentOffset = 0f;
            else
                _contentOffset = Mathf.Clamp(_contentOffset, minOffset, maxOffset);
        }

        bool ContainsTrack(Vector2 worldPoint)
        {
            if (trackRenderer == null || trackRenderer.sprite == null)
                return true;

            return trackRenderer.bounds.Contains(new Vector3(worldPoint.x, worldPoint.y, trackRenderer.bounds.center.z));
        }

        bool TryGetPointerWorldPoint(out Vector2 worldPoint)
        {
            worldPoint = default;
            var cam = ResolveCamera();
            if (cam == null)
                return false;

            var pointer = Pointer.current;
            if (pointer == null)
                return false;

            var screenPoint = pointer.position.ReadValue();
            var z = -cam.transform.position.z;
            var world = cam.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, z));
            worldPoint = world;
            return true;
        }

        Camera ResolveCamera()
        {
            return targetCamera != null ? targetCamera : Camera.main;
        }
    }
}
