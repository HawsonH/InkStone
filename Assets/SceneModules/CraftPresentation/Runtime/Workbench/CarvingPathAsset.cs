using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    [Serializable]
    public struct CarvingStroke
    {
        public string id;
        public bool closed;
        public Vector2[] points;
    }

    [CreateAssetMenu(fileName = "CarvingPath", menuName = "InkStone/Craft/Carving Path")]
    public sealed class CarvingPathAsset : ScriptableObject
    {
        [SerializeField] int version = 1;
        [SerializeField] string rawStoneContentId;
        [SerializeField] string designId;
        [SerializeField, Min(0)] int transitionSequence;
        [SerializeField] CarvingStroke[] strokes = Array.Empty<CarvingStroke>();

        public int Version => version;
        public string RawStoneContentId => rawStoneContentId;
        public string DesignId => designId;
        public int TransitionSequence => transitionSequence;
        public IReadOnlyList<CarvingStroke> Strokes => strokes;

        public void ConfigureIdentity(string rawId, string design, int transition)
        {
            rawStoneContentId = rawId?.Trim() ?? string.Empty;
            designId = design?.Trim() ?? string.Empty;
            transitionSequence = Mathf.Max(0, transition);
            version = Mathf.Max(3, version);
        }

        public void ReplaceImportedContent(int importedVersion, CarvingStroke[] importedStrokes)
        {
            version = Mathf.Max(1, importedVersion);
            strokes = importedStrokes ?? Array.Empty<CarvingStroke>();
        }

        public bool HasUsableStrokes()
        {
            if (strokes == null || strokes.Length == 0)
                return false;

            for (var i = 0; i < strokes.Length; i++)
            {
                if (strokes[i].points != null && strokes[i].points.Length >= 2)
                    return true;
            }

            return false;
        }

        public bool TryValidate(
            string expectedRawStoneContentId,
            string expectedDesignId,
            int expectedTransitionSequence,
            bool requireIdentity,
            out string error)
        {
            if (requireIdentity &&
                (!string.Equals(rawStoneContentId, expectedRawStoneContentId, StringComparison.Ordinal) ||
                 !string.Equals(designId, expectedDesignId, StringComparison.Ordinal) ||
                 transitionSequence != expectedTransitionSequence))
            {
                error = $"走线归属不匹配：期望 {expectedRawStoneContentId} / {expectedDesignId} / transition {expectedTransitionSequence}。";
                return false;
            }

            if (!HasUsableStrokes())
            {
                error = "走线文件缺失或为空。";
                return false;
            }

            for (var strokeIndex = 0; strokeIndex < strokes.Length; strokeIndex++)
            {
                var stroke = strokes[strokeIndex];
                if (stroke.points == null || stroke.points.Length < 2)
                {
                    error = $"走线 {strokeIndex + 1} 至少需要两个点。";
                    return false;
                }

                for (var pointIndex = 0; pointIndex < stroke.points.Length; pointIndex++)
                {
                    var point = stroke.points[pointIndex];
                    if (float.IsNaN(point.x) || float.IsInfinity(point.x) ||
                        float.IsNaN(point.y) || float.IsInfinity(point.y) ||
                        point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f)
                    {
                        error = $"走线 {strokeIndex + 1} 的点 {pointIndex + 1} 不在 0-1 归一化范围内。";
                        return false;
                    }
                }
            }

            error = null;
            return true;
        }
    }
}
