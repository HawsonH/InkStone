using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    /// <summary>Calculates carving accuracy from travelled distance, never from render-frame count.</summary>
    public static class CarvingTraceScore
    {
        const float PrecisionWeight = 0.7f;
        const float DisciplineWeight = 0.3f;

        public static float Calculate(float weightedDistanceQuality, float tracedDistance, float inToleranceDistance)
        {
            if (tracedDistance <= 0.0001f)
                return 0f;

            var precision = Mathf.Clamp01(weightedDistanceQuality / tracedDistance);
            var discipline = Mathf.Clamp01(inToleranceDistance / tracedDistance);
            return Mathf.Clamp01(precision * PrecisionWeight + discipline * DisciplineWeight) * 100f;
        }
    }
}
