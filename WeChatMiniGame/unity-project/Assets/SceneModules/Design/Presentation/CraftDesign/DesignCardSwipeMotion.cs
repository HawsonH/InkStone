using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    /// <summary>无状态的卡牌横滑计算，保持输入判定可独立验证。</summary>
    internal static class DesignCardSwipeMotion
    {
        public static float ApplyProgressiveResistance(float rawDelta, float threshold, float resistanceDistance)
        {
            var absolute = Mathf.Abs(rawDelta);
            if (absolute <= threshold)
                return rawDelta;

            var excess = absolute - threshold;
            var resisted = threshold + resistanceDistance * Mathf.Log(1f + excess / resistanceDistance);
            return Mathf.Sign(rawDelta) * resisted;
        }

        public static bool TryGetCommitFingerDirection(
            Vector2 displacement,
            Vector2 velocity,
            float distanceThreshold,
            float flickVelocityThreshold,
            out int fingerDirection)
        {
            var distanceCommit = IsHorizontalDominant(displacement) && Mathf.Abs(displacement.x) >= distanceThreshold;
            var flickCommit = IsHorizontalDominant(velocity) && Mathf.Abs(velocity.x) >= flickVelocityThreshold;
            if (!distanceCommit && !flickCommit)
            {
                fingerDirection = 0;
                return false;
            }

            var directionSource = flickCommit ? velocity.x : displacement.x;
            fingerDirection = directionSource < 0f ? -1 : 1;
            return true;
        }

        public static float ResolveFlySpeed(float horizontalVelocity, float multiplier, float minimumSpeed, float maximumSpeed)
        {
            return Mathf.Clamp(Mathf.Abs(horizontalVelocity) * multiplier, minimumSpeed, maximumSpeed);
        }

        static bool IsHorizontalDominant(Vector2 value)
        {
            return Mathf.Abs(value.x) > Mathf.Abs(value.y);
        }
    }

    /// <summary>用未缩放时间采样世界坐标速度，降低 InputSystem 离散事件的抖动。</summary>
    internal sealed class DesignCardSwipeVelocityTracker
    {
        Vector2 _lastPosition;
        float _lastTime;

        public Vector2 Velocity { get; private set; }

        public void Begin(Vector2 position, float time)
        {
            _lastPosition = position;
            _lastTime = time;
            Velocity = Vector2.zero;
        }

        public void Sample(Vector2 position, float time, float smoothing)
        {
            var deltaTime = time - _lastTime;
            if (deltaTime <= Mathf.Epsilon)
                return;

            var instantaneous = (position - _lastPosition) / deltaTime;
            var blend = 1f - Mathf.Exp(-smoothing * deltaTime);
            Velocity = Vector2.Lerp(Velocity, instantaneous, blend);
            _lastPosition = position;
            _lastTime = time;
        }
    }
}
