namespace InkStone.SceneModules.Design.Contracts
{

public enum DesignStoneShape
{
    Rectangular
}

public enum DesignStoneMaterial
{
    DuanStone
}

public enum DesignStoneGrade
{
    Common
}

/// <summary>
/// Immutable, module-owned input data. Callers map their stone model into this snapshot.
/// </summary>
public sealed class DesignStoneSnapshot
{
    public DesignStoneSnapshot(
        DesignStoneShape shape,
        DesignStoneMaterial material,
        DesignStoneGrade grade)
    {
        Shape = shape;
        Material = material;
        Grade = grade;
    }

    public DesignStoneShape Shape { get; }

    public DesignStoneMaterial Material { get; }

    public DesignStoneGrade Grade { get; }
}
}