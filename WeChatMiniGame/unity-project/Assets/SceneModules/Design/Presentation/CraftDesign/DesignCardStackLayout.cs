using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    public sealed partial class DesignCardStack
    {
        void CollectExistingCards()
        {
            var existing = GetComponentsInChildren<DesignDrawingSheet>(true);
            for (var i = 0; i < existing.Length; i++)
            {
                if (!_cards.Contains(existing[i]))
                    _cards.Add(existing[i]);
            }

            if (cardPrefab == null && _cards.Count > 0)
                cardPrefab = _cards[0];
        }

        void EnsureCardPool()
        {
            while (_cards.Count < VisibleCardCount && cardPrefab != null)
            {
                var card = Instantiate(cardPrefab, transform);
                card.name = "DesignCard" + _cards.Count;
                _cards.Add(card);
            }
        }

        void ApplyCardLayout()
        {
            ApplyOrbitLayout();
        }

        void ApplyOrbitLayout()
        {
            _orbitTemplateIndices.Clear();
            var visibleCount = VisibleCardCount;
            if (_templates.Count == 0)
            {
                for (var i = 0; i < _cards.Count; i++)
                    if (_cards[i] != null)
                        _cards[i].gameObject.SetActive(false);
                return;
            }

            var baseIndex = Mathf.FloorToInt(_orbitPosition);
            var fraction = _orbitPosition - baseIndex;
            var states = new System.Collections.Generic.List<OrbitState>(visibleCount);
            var relativeSlots = new[] { 0, -1, 1, -2, 2 };
            for (var slot = 0; slot < visibleCount; slot++)
            {
                var relative = relativeSlots[slot];
                var templateIndex = WrapIndex(baseIndex + relative);
                var steps = Mathf.Max(2, visibleCount);
                var angle = visibleCount == 2 && relative != 0
                    ? Mathf.Sign(relative) * Mathf.PI * 0.62f
                    : (relative - fraction) * Mathf.PI * 2f / steps;
                var front = (Mathf.Cos(angle) + 1f) * 0.5f;
                states.Add(new OrbitState
                {
                    Card = _cards[slot],
                    TemplateIndex = templateIndex,
                    Position = orbitCenterLocalPosition + new Vector3(
                        Mathf.Sin(angle) * orbitHorizontalRadius,
                        -Mathf.Cos(angle) * orbitVerticalRadius,
                        0f),
                    Scale = Mathf.Lerp(orbitRearScale, 1f, front),
                    Opacity = Mathf.Lerp(orbitRearOpacity, 1f, front),
                    Depth = front
                });
            }

            states.Sort((left, right) => left.Depth.CompareTo(right.Depth));
            for (var order = 0; order < states.Count; order++)
            {
                var state = states[order];
                if (state.Card == null)
                    continue;

                if (!state.Card.gameObject.activeSelf)
                    state.Card.gameObject.SetActive(true);
                state.Card.ApplyInkstoneVisual(
                    _templates[state.TemplateIndex].overlayPattern,
                    visibleContentWidth,
                    visibleContentHeight,
                    frontPaperSortingOrder + order * 2);
                state.Card.transform.localPosition = state.Position;
                state.Card.transform.localRotation = Quaternion.identity;
                state.Card.transform.localScale = Vector3.one * state.Scale;
                state.Card.SetOpacity(state.Opacity);
                _orbitTemplateIndices[state.Card] = state.TemplateIndex;
            }

            for (var i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (card == null)
                    continue;

                var visible = i < visibleCount;
                if (card.gameObject.activeSelf != visible)
                    card.gameObject.SetActive(visible);
            }
        }

        struct OrbitState
        {
            public DesignDrawingSheet Card;
            public int TemplateIndex;
            public Vector3 Position;
            public float Scale;
            public float Opacity;
            public float Depth;
        }

        void ApplyDragLayout(float rawHorizontalDelta)
        {
            if (_cards.Count == 0 || _cards[0] == null)
                return;

            var resistedDelta = DesignCardSwipeMotion.ApplyProgressiveResistance(
                rawHorizontalDelta,
                swipeThreshold,
                postThresholdResistanceDistance);
            SetCardPosition(_cards[0], GetSlotPosition(0) + Vector3.right * resistedDelta);

            // 后排保持原位，前卡完全飞出后再依次补位，避免拖动阶段抢位。
        }

        void PrepareDirectionalCards(int fingerDirection)
        {
            if (fingerDirection == 0 || _templates.Count == 0)
                return;

            _dragFingerDirection = fingerDirection;
            var selectionDelta = SelectionDeltaForFinger(fingerDirection);
            var visibleCount = VisibleCardCount;
            for (var i = 1; i < visibleCount; i++)
            {
                if (_cards[i] != null)
                    SetCardEntry(_cards[i], _selectedIndex + selectionDelta + i - 1, i);
            }
        }

        void CompleteSuccessfulSwitch(int fingerDirection)
        {
            _selectedIndex = WrapIndex(_selectedIndex + SelectionDeltaForFinger(fingerDirection));
            RotateCardPoolForward();
            _dragFingerDirection = 0;
            ApplyCardLayout();
            SelectionChanged?.Invoke(_selectedIndex);
        }

        void RotateCardPoolForward()
        {
            if (_cards.Count <= 1)
                return;

            var outgoing = _cards[0];
            _cards.RemoveAt(0);
            _cards.Add(outgoing);
        }

        void SetCardEntry(DesignDrawingSheet card, int templateIndex, int slotIndex)
        {
            var entry = _templates[WrapIndex(templateIndex)];
            card.ApplyCardVisual(
                paperSprite,
                entry.overlayPattern,
                paperWorldWidth,
                frontPaperSortingOrder - slotIndex * 2);
        }

        void SetCardPosition(DesignDrawingSheet card, Vector3 localPosition)
        {
            card.transform.localPosition = localPosition;
            card.transform.localRotation = Quaternion.identity;
        }

        float GetCardOpacity(int slotIndex)
        {
            if (slotIndex <= 0)
                return 1f;

            return Mathf.Max(minimumRearCardOpacity, 1f - slotIndex * rearCardOpacityFalloff);
        }

        Vector3 GetSlotPosition(int slotIndex)
        {
            return frontCardLocalPosition + (Vector3)(stackOffset * slotIndex);
        }
    }
}
