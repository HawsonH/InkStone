namespace InkStone.Global.Contracts.Navigation
{
public sealed class BlackBoxProductionData
{
    public bool HasStone { get; internal set; }
    public string StoneId { get; internal set; } = string.Empty;
    public string StoneName { get; internal set; } = "端砚原石";
    public string MineName { get; internal set; } = "端溪 · 老坑";
    public string StoneGrade { get; internal set; } = "上质石";
    public float StoneScore { get; internal set; } = 16f;
    public float ValueMultiplier { get; internal set; } = 1.35f;
    public string DesignDraftId { get; internal set; } = string.Empty;
    public string DesignDraftName { get; internal set; } = "经典矩形端砚";
    public float CarveRawScore { get; internal set; }
    public float GrindRawScore { get; internal set; }
    public float WaxRawScore { get; internal set; }
    public string Stage { get; internal set; } = "RawStone";
}

public static class BlackBoxSceneSession
{
    public static string SelectedDesignGrade { get; set; } = "二级";
    public static BlackBoxProductionData Current { get; } = new BlackBoxProductionData();

    public static void BeginStone(string stoneId, string stoneName, string mineName, string stoneGrade,
        float stoneScore, float valueMultiplier)
    {
        Current.HasStone = true;
        Current.StoneId = stoneId;
        Current.StoneName = stoneName;
        Current.MineName = mineName;
        Current.StoneGrade = stoneGrade;
        Current.StoneScore = stoneScore;
        Current.ValueMultiplier = valueMultiplier;
        Current.DesignDraftId = string.Empty;
        Current.DesignDraftName = "尚未选择";
        Current.CarveRawScore = 0f;
        Current.GrindRawScore = 0f;
        Current.WaxRawScore = 0f;
        Current.Stage = "RawStone";
    }

    public static void EnsureDemoStone()
    {
        if (!Current.HasStone)
            BeginStone("stone-demo", "端砚原石", "端溪 · 老坑", "上质石", 16f, 1.35f);
    }

    public static void SelectDraft(string draftId, string draftName)
    {
        EnsureDemoStone();
        Current.DesignDraftId = draftId;
        Current.DesignDraftName = draftName;
        Current.Stage = "Carving";
    }

    public static void CompleteCarving(float score)
    {
        EnsureDemoStone();
        Current.CarveRawScore = score;
        Current.Stage = "PolishingAndWaxing";
    }

    public static void CompletePolishingAndWaxing(float grindingScore, float waxScore)
    {
        EnsureDemoStone();
        Current.GrindRawScore = grindingScore;
        Current.WaxRawScore = waxScore;
        Current.Stage = "Finished";
    }
}
}
