using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    [CreateAssetMenu(fileName = "DuanStoneGachaTable", menuName = "InkStone/Craft/Duan Stone Gacha Table")]
    public sealed class DuanStoneGachaTable : ScriptableObject
    {
        [SerializeField] Sprite coatedSilhouette;
        [Header("Quality Weights")]
        [SerializeField, Min(0f)] float commonQualityWeight = 55f;
        [SerializeField, Min(0f)] float goodQualityWeight = 25f;
        [SerializeField, Min(0f)] float fineQualityWeight = 13f;
        [SerializeField, Min(0f)] float treasureQualityWeight = 6f;
        [SerializeField, Min(0f)] float masterpieceQualityWeight = 1f;
        [SerializeField] DuanStoneEntry[] entries =
        {
            new DuanStoneEntry
            {
                id = "flat_round",
                kind = DuanStoneKind.ZiDuan,
                form = DuanStoneForm.FlatRound,
                displayName = "紫端",
                weight = 1f,
            },
        };

        public Sprite CoatedSilhouette => coatedSilhouette;

        public DuanStoneQuality RollQuality() => RollQuality(UnityEngine.Random.value);

        public DuanStoneQuality RollQuality(float normalizedRoll)
        {
            var common = Mathf.Max(0f, commonQualityWeight);
            var good = Mathf.Max(0f, goodQualityWeight);
            var fine = Mathf.Max(0f, fineQualityWeight);
            var treasure = Mathf.Max(0f, treasureQualityWeight);
            var masterpiece = Mathf.Max(0f, masterpieceQualityWeight);
            var total = common + good + fine + treasure + masterpiece;
            if (total <= 0f) return DuanStoneQuality.Common;
            var roll = Mathf.Clamp01(normalizedRoll) * total;
            if ((roll -= common) < 0f) return DuanStoneQuality.Common;
            if ((roll -= good) < 0f) return DuanStoneQuality.Good;
            if ((roll -= fine) < 0f) return DuanStoneQuality.Fine;
            return roll < treasure ? DuanStoneQuality.Treasure : DuanStoneQuality.Masterpiece;
        }

        public bool TryRoll(out DuanStoneEntry result)
        {
            result = default;

            if (entries == null || entries.Length == 0)
                return false;

            var totalWeight = 0f;
            foreach (var entry in entries)
                totalWeight += entry.weight;

            if (totalWeight <= 0f)
                return false;

            var roll = Random.value * totalWeight;
            foreach (var entry in entries)
            {
                if (entry.weight <= 0f || entry.sprite == null)
                    continue;

                roll -= entry.weight;
                if (roll > 0f)
                    continue;

                result = entry;
                return true;
            }

            foreach (var entry in entries)
            {
                if (entry.sprite == null)
                    continue;

                result = entry;
                return true;
            }

            return false;
        }

        /// <summary>按形制生成不重复的鉴别槽位内容；槽位多于内容时才允许循环。</summary>
        public DuanStoneEntry[] BuildUniqueSelection(int count)
        {
            if (count <= 0 || entries == null || entries.Length == 0)
                return System.Array.Empty<DuanStoneEntry>();

            var usable = new System.Collections.Generic.List<DuanStoneEntry>();
            foreach (var entry in entries)
            {
                if (entry.sprite == null) continue;
                usable.Add(entry);
            }
            if (usable.Count == 0) return System.Array.Empty<DuanStoneEntry>();
            if (usable.Count < 6)
            {
                var seed = usable[0];
                usable.Clear();
                for (var formIndex = 0; formIndex < 6; formIndex++)
                {
                    var generated = seed;
                    generated.form = (DuanStoneForm)formIndex;
                    generated.id = generated.form.ToString().ToLowerInvariant();
                    generated.displayName = "紫端 · " + DuanStonePresentation.FormDisplayName(generated.form);
                    usable.Add(generated);
                }
            }

            for (var index = usable.Count - 1; index > 0; index--)
            {
                var swap = UnityEngine.Random.Range(0, index + 1);
                (usable[index], usable[swap]) = (usable[swap], usable[index]);
            }

            var result = new DuanStoneEntry[count];
            for (var index = 0; index < count; index++)
                result[index] = usable[index % usable.Count];
            return result;
        }

        public bool TryGetByKind(DuanStoneKind kind, out DuanStoneEntry result)
        {
            result = default;
            if (entries == null)
                return false;

            foreach (var entry in entries)
            {
                if (entry.kind != kind || entry.sprite == null)
                    continue;

                result = entry;
                return true;
            }

            return false;
        }

        public bool TryGetByForm(DuanStoneForm form, out DuanStoneEntry result)
        {
            result = default;
            if (entries == null) return false;
            foreach (var entry in entries)
            {
                if (entry.form != form || entry.sprite == null) continue;
                result = entry;
                return true;
            }
            return false;
        }
    }
}
