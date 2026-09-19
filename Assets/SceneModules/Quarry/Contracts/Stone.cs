namespace InkStone.SceneModules.Quarry.Contracts
{

public enum StoneShape
{
    Rectangular
}

public enum StoneMaterial
{
    DuanStone
}

public enum StoneGrade
{
    Common
}

public sealed class Stone
{
    public Stone(StoneShape shape, StoneMaterial material, StoneGrade grade)
    {
        Shape = shape;
        Material = material;
        Grade = grade;
    }

    public StoneShape Shape { get; }

    public StoneMaterial Material { get; }

    public StoneGrade Grade { get; }
}
}
