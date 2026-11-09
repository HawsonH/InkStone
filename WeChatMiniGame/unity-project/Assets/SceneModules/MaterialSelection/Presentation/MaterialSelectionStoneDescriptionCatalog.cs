using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.MaterialSelection
{
    [CreateAssetMenu(menuName = "InkStone/Material Selection/Stone Descriptions", fileName = "MaterialSelectionStoneDescriptions")]
    public sealed class MaterialSelectionStoneDescriptionCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string rawStoneContentId;
            [TextArea(3, 6)] [SerializeField] private string description;

            public string RawStoneContentId => rawStoneContentId;
            public string Description => description;
        }

        [SerializeField] private List<Entry> entries = new();

        public string GetDescriptionOrEmpty(string rawStoneContentId)
        {
            if (string.IsNullOrWhiteSpace(rawStoneContentId)) return string.Empty;
            for (var index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                if (entry != null && string.Equals(entry.RawStoneContentId, rawStoneContentId, StringComparison.Ordinal))
                    return entry.Description ?? string.Empty;
            }

            return string.Empty;
        }
    }
}
