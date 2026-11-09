using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.GameContent.Art
{
    [Serializable]
    public sealed class QuarryDropQuantityEntry
    {
        [Min(1)] public int Count = 1;
        [Min(1)] public int Weight = 1;
    }

    [Serializable]
    public sealed class QuarryRawStoneDropEntry
    {
        public string RawStoneContentId = string.Empty;
        public string ShapeId = string.Empty;
        public string MaterialId = string.Empty;
        [Min(1)] public int Weight = 1;
    }

    [Serializable]
    public sealed class QuarryGradeDropEntry
    {
        public string GradeId = string.Empty;
        [Min(0)] public int BaseScore;
        [Min(1)] public int Weight = 1;
    }

    [CreateAssetMenu(fileName = "QuarryDropTable", menuName = "InkStone/Game Content/Quarry Drop Table")]
    public sealed class QuarryDropTable : ScriptableObject
    {
        [SerializeField] private List<QuarryDropQuantityEntry> _quantities = new();
        [SerializeField] private List<QuarryRawStoneDropEntry> _rawStones = new();
        [SerializeField] private List<QuarryGradeDropEntry> _grades = new();

        public IReadOnlyList<QuarryDropQuantityEntry> Quantities => _quantities;
        public IReadOnlyList<QuarryRawStoneDropEntry> RawStones => _rawStones;
        public IReadOnlyList<QuarryGradeDropEntry> Grades => _grades;

        public void Configure(
            IEnumerable<QuarryDropQuantityEntry> quantities,
            IEnumerable<QuarryRawStoneDropEntry> rawStones,
            IEnumerable<QuarryGradeDropEntry> grades)
        {
            _quantities = new List<QuarryDropQuantityEntry>(quantities ?? throw new ArgumentNullException(nameof(quantities)));
            _rawStones = new List<QuarryRawStoneDropEntry>(rawStones ?? throw new ArgumentNullException(nameof(rawStones)));
            _grades = new List<QuarryGradeDropEntry>(grades ?? throw new ArgumentNullException(nameof(grades)));
        }

        public IReadOnlyList<string> ValidateTable(string locationId)
        {
            var errors = new List<string>();
            ValidateWeighted(_quantities, entry => entry != null && entry.Count > 0 && entry.Weight > 0, "产出数量", errors);
            ValidateWeighted(_rawStones, entry => entry != null && !string.IsNullOrWhiteSpace(entry.RawStoneContentId) &&
                !string.IsNullOrWhiteSpace(entry.ShapeId) && !string.IsNullOrWhiteSpace(entry.MaterialId) && entry.Weight > 0, "原石类型", errors);
            ValidateWeighted(_grades, entry => entry != null && !string.IsNullOrWhiteSpace(entry.GradeId) && entry.BaseScore >= 0 && entry.Weight > 0, "品级", errors);
            for (var i = 0; i < errors.Count; i++) errors[i] = $"地点 '{locationId}' 的掉落表{errors[i]}";
            return errors;
        }

        private static void ValidateWeighted<T>(IReadOnlyList<T> entries, Func<T, bool> valid, string label, List<string> errors)
        {
            if (entries == null || entries.Count == 0)
            {
                errors.Add($"缺少{label}配置。 ");
                return;
            }
            for (var index = 0; index < entries.Count; index++)
                if (!valid(entries[index])) errors.Add($"第 {index + 1} 项{label}无效。 ");
        }
    }
}
