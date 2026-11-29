using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    public readonly struct DuanStoneQualityProfile
    {
        public readonly string DisplayName;
        public readonly Color Color;
        public readonly int ParticleDensity;
        public readonly float MaterialScore;
        public readonly float PriceMultiplier;

        public DuanStoneQualityProfile(string displayName, Color color, int particleDensity, float materialScore, float priceMultiplier)
        {
            DisplayName = displayName;
            Color = color;
            ParticleDensity = particleDensity;
            MaterialScore = materialScore;
            PriceMultiplier = priceMultiplier;
        }
    }

    public static class DuanStonePresentation
    {
        public static string FormDisplayName(DuanStoneForm form) => form switch
        {
            DuanStoneForm.SquareSlab => "方板",
            DuanStoneForm.Wedge => "楔形",
            DuanStoneForm.LongBar => "长条",
            DuanStoneForm.Pebble => "卵形",
            DuanStoneForm.MountainFreeform => "山形随形",
            _ => "扁圆",
        };

        public static DuanStoneQualityProfile Quality(DuanStoneQuality quality) => quality switch
        {
            DuanStoneQuality.Good => new DuanStoneQualityProfile("良品", new Color(0.263f, 0.663f, 0.561f, 1f), 8, 65f, 1.2f),
            DuanStoneQuality.Fine => new DuanStoneQualityProfile("精品", new Color(0.267f, 0.467f, 0.859f, 1f), 12, 78f, 1.5f),
            DuanStoneQuality.Treasure => new DuanStoneQualityProfile("珍品", new Color(0.584f, 0.325f, 0.757f, 1f), 18, 90f, 2f),
            DuanStoneQuality.Masterpiece => new DuanStoneQualityProfile("绝品", new Color(0.945f, 0.667f, 0.102f, 1f), 26, 100f, 3f),
            _ => new DuanStoneQualityProfile("普通", new Color(0.58f, 0.545f, 0.478f, 1f), 4, 50f, 1f),
        };

        public static bool IsPreferred(DuanStoneForm form, string templateId)
        {
            return form switch
            {
                DuanStoneForm.FlatRound => templateId == "cloud" || templateId == "crane",
                DuanStoneForm.SquareSlab => templateId == "landscape" || templateId == "plain",
                DuanStoneForm.Wedge => templateId == "cloud" || templateId == "bamboo",
                DuanStoneForm.LongBar => templateId == "bamboo" || templateId == "crane",
                DuanStoneForm.Pebble => templateId == "plain" || templateId == "cloud",
                DuanStoneForm.MountainFreeform => templateId == "landscape" || templateId == "cloud",
                _ => false,
            };
        }

        public static float DesignScore(DuanStoneForm form, string templateId)
        {
            var baseScore = templateId switch
            {
                "cloud" => 70f,
                "bamboo" => 75f,
                "crane" => 80f,
                "landscape" => 85f,
                _ => 60f,
            };
            return Mathf.Min(100f, baseScore + (IsPreferred(form, templateId) ? 15f : 0f));
        }
    }
}
