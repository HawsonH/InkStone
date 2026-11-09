using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    [Serializable]
    public struct CarvingPathLibraryEntry
    {
        [Tooltip("原石内容身份；与 ArtSpriteCatalog 的 ProcessFrame 使用相同键。")]
        public string rawStoneContentId;
        [Tooltip("设计稿稳定 ID。")]
        public string designId;
        [Min(0)] public int transitionSequence;
        [Tooltip("0: Draft to Carving/001; N: Carving/N to Carving/N+1.")]
        public CarvingPathAsset transitionPath;

        // Serialized only so existing assets can be migrated by the editor repair tool.
        public DuanStoneKind stoneKind;
        public string templateId;
        [Min(0)] public int stepIndex;
        [Tooltip("该步骤的砚面图；与走线文件一对一。")]
        public Sprite stepSprite;
        [Tooltip("可在 CarvingPaths 文件夹中直接编辑或重新导入。")]
        public CarvingPathAsset path;
    }

    [CreateAssetMenu(fileName = "CarvingPathLibrary", menuName = "InkStone/Craft/Carving Path Library")]
    public sealed class CarvingPathLibrary : ScriptableObject
    {
        const string ResourcePath = "HandmakeInkstone/CarvingPathLibrary";
        [SerializeField] CarvingPathLibraryEntry[] entries = Array.Empty<CarvingPathLibraryEntry>();

        public IReadOnlyList<CarvingPathLibraryEntry> Entries => entries;
        public static CarvingPathLibrary Load() => Resources.Load<CarvingPathLibrary>(ResourcePath);
        public void ReplaceEntries(CarvingPathLibraryEntry[] value) => entries = value ?? Array.Empty<CarvingPathLibraryEntry>();

        public bool TryGetExact(
            string rawStoneContentId,
            string designId,
            int transitionSequence,
            out CarvingPathAsset path,
            out string error)
        {
            var matchingCount = 0;
            CarvingPathLibraryEntry match = default;
            foreach (var candidate in entries)
            {
                if (!string.Equals(candidate.rawStoneContentId, rawStoneContentId, StringComparison.Ordinal) ||
                    !string.Equals(candidate.designId, designId, StringComparison.Ordinal) ||
                    candidate.transitionSequence != transitionSequence)
                    continue;
                matchingCount++;
                match = candidate;
            }

            if (matchingCount > 1)
            {
                path = null;
                error = "走线资源重复登记：" + rawStoneContentId + " / " + designId + " / transition " + transitionSequence;
                return false;
            }
            if (matchingCount == 1)
            {
                if (match.transitionPath == null || !match.transitionPath.HasUsableStrokes())
                {
                    path = null;
                    error = "走线文件缺失或为空：" + designId + " / transition " + transitionSequence;
                    return false;
                }
                if (!string.IsNullOrWhiteSpace(match.transitionPath.RawStoneContentId) &&
                    !match.transitionPath.TryValidate(rawStoneContentId, designId, transitionSequence, true, out error))
                {
                    path = null;
                    return false;
                }
                path = match.transitionPath;
                error = null;
                return true;
            }
            path = null;
            error = "未登记走线资源：" + rawStoneContentId + " / " + designId + " / transition " + transitionSequence;
            return false;
        }
    }
}
