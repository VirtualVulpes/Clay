namespace Clay.Planet;

public enum Face
{
    Front,
    Right,
    Back,
    Left,
    Top,
    Bottom
}

public record struct NodeComponent
{
    public Face Face;
    public uint Level;
    public uint X;
    public uint Y;
}