using System.Collections;
using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    public sealed partial class DesignCardStack
    {
        IEnumerator AnimateBack()
        {
            var visibleCount = VisibleCardCount;
            var velocities = new Vector3[visibleCount];
            var elapsed = 0f;
            while (elapsed < maximumReturnDuration && !AreCardsAtRest(visibleCount))
            {
                elapsed += Time.unscaledDeltaTime;
                for (var i = 0; i < visibleCount; i++)
                {
                    var card = _cards[i];
                    if (card == null)
                        continue;

                    card.transform.localPosition = Vector3.SmoothDamp(
                        card.transform.localPosition,
                        GetSlotPosition(i),
                        ref velocities[i],
                        returnSmoothTime,
                        Mathf.Infinity,
                        Time.unscaledDeltaTime);
                }
                yield return null;
            }

            _dragFingerDirection = 0;
            ApplyCardLayout();
            _isAnimating = false;
        }

        IEnumerator AnimateSwitch(int fingerDirection, float flySpeed)
        {
            var visibleCount = VisibleCardCount;
            if (visibleCount == 0 || _cards[0] == null)
            {
                _isAnimating = false;
                yield break;
            }

            var startPositions = new Vector3[visibleCount];
            for (var i = 0; i < visibleCount; i++)
                startPositions[i] = _cards[i].transform.localPosition;

            var flyTarget = GetFlyTarget(_cards[0].transform.localPosition, fingerDirection);
            var flyDistance = Vector3.Distance(startPositions[0], flyTarget);
            var travelled = 0f;
            while (travelled < flyDistance)
            {
                travelled = Mathf.Min(flyDistance, travelled + flySpeed * Time.unscaledDeltaTime);
                _cards[0].transform.localPosition = Vector3.MoveTowards(
                    startPositions[0],
                    flyTarget,
                    travelled);
                yield return null;
            }

            yield return AnimateRearCardsAdvance(startPositions, visibleCount);
            CompleteSuccessfulSwitch(fingerDirection);
            var recycledCard = _cards[visibleCount - 1];
            if (recycledCard != null)
                yield return AnimateRecycledCardAppearance(recycledCard);
            _isAnimating = false;
        }

        IEnumerator AnimateRearCardsAdvance(Vector3[] startPositions, int visibleCount)
        {
            if (visibleCount <= 1)
                yield break;

            for (var i = 1; i < visibleCount; i++)
            {
                if (_cards[i] != null)
                    _cards[i].SetRearBlur(i > 1, rearCardBlurSize);
            }

            var elapsed = 0f;
            while (elapsed < cardAdvanceDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / cardAdvanceDuration);
                for (var i = 1; i < visibleCount; i++)
                {
                    if (_cards[i] != null)
                    {
                        SetCardPosition(_cards[i], Vector3.Lerp(startPositions[i], GetSlotPosition(i - 1), t));
                        _cards[i].SetOpacity(Mathf.Lerp(GetCardOpacity(i), GetCardOpacity(i - 1), t));
                    }
                }
                yield return null;
            }
        }

        IEnumerator AnimateRecycledCardAppearance(DesignDrawingSheet card)
        {
            var finalScale = card.transform.localScale;
            card.transform.localScale = Vector3.zero;
            var elapsed = 0f;
            while (elapsed < recycledCardAppearDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                card.transform.localScale = Vector3.Lerp(
                    Vector3.zero,
                    finalScale,
                    Mathf.Clamp01(elapsed / recycledCardAppearDuration));
                yield return null;
            }

            card.transform.localScale = finalScale;
        }

        bool AreCardsAtRest(int visibleCount)
        {
            const float positionTolerance = 0.0025f;
            for (var i = 0; i < visibleCount; i++)
            {
                if (_cards[i] != null && Vector3.Distance(_cards[i].transform.localPosition, GetSlotPosition(i)) > positionTolerance)
                    return false;
            }
            return true;
        }

        Vector3 GetFlyTarget(Vector3 currentLocalPosition, int fingerDirection)
        {
            var cameraToUse = GetInputCamera();
            if (cameraToUse == null)
                return currentLocalPosition + Vector3.right * fingerDirection * (paperWorldWidth + exitMargin);

            var currentWorldPosition = transform.TransformPoint(currentLocalPosition);
            var cameraDistance = Mathf.Abs(currentWorldPosition.z - cameraToUse.transform.position.z);
            var viewportX = fingerDirection < 0 ? 0f : 1f;
            var viewportEdge = cameraToUse.ViewportToWorldPoint(new Vector3(viewportX, 0.5f, cameraDistance));
            var targetWorldPosition = new Vector3(
                viewportEdge.x + fingerDirection * (paperWorldWidth * 0.5f + exitMargin),
                currentWorldPosition.y,
                currentWorldPosition.z);
            return transform.InverseTransformPoint(targetWorldPosition);
        }

        void HandleOrbitInput()
        {
            if (_templates.Count == 0)
                return;

            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer == null)
                return;

            if (pointer.press.wasPressedThisFrame)
                BeginOrbitPointer(pointer.position.ReadValue());
            else if (_orbitDragging && pointer.press.isPressed)
                ContinueOrbitPointer(pointer.position.ReadValue());
            else if (_orbitDragging && pointer.press.wasReleasedThisFrame)
                EndOrbitPointer();
        }

        void BeginOrbitPointer(Vector2 screenPosition)
        {
            if (!TryGetWorldPoint(screenPosition, out var worldPosition))
                return;

            var card = FindTopmostOrbitCard(worldPosition);
            if (card == null || !_orbitTemplateIndices.TryGetValue(card, out var index))
                return;

            if (index != SelectedIndex)
            {
                BeginOrbitSnap(index);
                return;
            }

            if (_templates.Count <= 1)
                return;

            _orbitDragging = true;
            _orbitSnapping = false;
            _orbitVelocity = 0f;
            _pressWorldPosition = worldPosition;
            SetInteracting(true);
        }

        void ContinueOrbitPointer(Vector2 screenPosition)
        {
            if (!TryGetWorldPoint(screenPosition, out var worldPosition))
                return;

            var horizontalDelta = worldPosition.x - _pressWorldPosition.x;
            var stepDelta = -horizontalDelta / (orbitWorldUnitsPerStep * Mathf.Max(.001f, transform.lossyScale.x));
            _orbitPosition += stepDelta;
            _orbitVelocity = Mathf.Clamp(stepDelta / Mathf.Max(0.001f, Time.unscaledDeltaTime), -8f, 8f);
            _pressWorldPosition = worldPosition;
            ApplyCardLayout();
        }

        void EndOrbitPointer()
        {
            _orbitDragging = false;
            if (Mathf.Abs(_orbitVelocity) < 0.05f)
                BeginOrbitSnap(WrapIndex(Mathf.RoundToInt(_orbitPosition)));
        }

        void UpdateOrbitMotion()
        {
            if (_orbitDragging || _templates.Count == 0)
                return;

            if (Mathf.Abs(_orbitVelocity) > 0.001f)
            {
                _orbitPosition += _orbitVelocity * Time.unscaledDeltaTime;
                _orbitVelocity = Mathf.MoveTowards(
                    _orbitVelocity,
                    0f,
                    orbitInertiaDeceleration * Time.unscaledDeltaTime);
                ApplyCardLayout();
                if (Mathf.Abs(_orbitVelocity) <= 0.001f)
                    BeginOrbitSnap(WrapIndex(Mathf.RoundToInt(_orbitPosition)));
                return;
            }

            if (!_orbitSnapping)
                return;

            _orbitSnapElapsed += Time.unscaledDeltaTime;
            var progress = Mathf.Clamp01(_orbitSnapElapsed / orbitSnapDuration);
            _orbitPosition = Mathf.Lerp(_orbitSnapStart, _orbitSnapTarget, Mathf.SmoothStep(0f, 1f, progress));
            ApplyCardLayout();
            if (progress < 1f)
                return;

            _orbitPosition = _orbitSnapTarget;
            _selectedIndex = WrapIndex(Mathf.RoundToInt(_orbitPosition));
            _orbitSnapping = false;
            SetInteracting(false);
            ApplyCardLayout();
            NotifyOrbitSelectionSettled();
        }

        void BeginOrbitSnap(int targetIndex)
        {
            if (_templates.Count == 0)
                return;

            var target = WrapIndex(targetIndex);
            var nearest = Mathf.RoundToInt(_orbitPosition);
            var normalizedNearest = WrapIndex(nearest);
            var delta = target - normalizedNearest;
            if (delta > _templates.Count / 2)
                delta -= _templates.Count;
            if (delta < -_templates.Count / 2)
                delta += _templates.Count;

            _orbitSnapStart = _orbitPosition;
            _orbitSnapTarget = nearest + delta;
            _orbitSnapElapsed = 0f;
            _orbitVelocity = 0f;
            _orbitSnapping = true;
            SetInteracting(true);
        }

        DesignDrawingSheet FindTopmostOrbitCard(Vector2 worldPosition)
        {
            DesignDrawingSheet result = null;
            var highestOrder = int.MinValue;
            foreach (var card in _cards)
            {
                if (card == null || !card.gameObject.activeInHierarchy)
                    continue;

                var renderer = card.PatternRenderer;
                if (renderer == null || !renderer.enabled || renderer.sprite == null)
                    continue;

                var bounds = renderer.bounds;
                if (!bounds.Contains(new Vector3(worldPosition.x, worldPosition.y, bounds.center.z)) ||
                    renderer.sortingOrder <= highestOrder)
                    continue;

                result = card;
                highestOrder = renderer.sortingOrder;
            }
            return result;
        }

        void SetInteracting(bool interacting)
        {
            if (_isInteracting == interacting)
                return;

            _isInteracting = interacting;
            InteractionChanged?.Invoke(interacting);
        }

        void NotifyOrbitSelectionSettled()
        {
            if (_templates.Count == 0)
                return;

            _selectedIndex = WrapIndex(Mathf.RoundToInt(_orbitPosition));
            if (_selectedIndex == _lastSettledIndex)
                return;

            _lastSettledIndex = _selectedIndex;
            SelectionChanged?.Invoke(_selectedIndex);
        }
    }
}
