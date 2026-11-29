using Armature.Core;
using Brutal.Numerics;

namespace Clay.Planet;

public class BodyChunk
{
    public double3 Center;
    public Face Face;
    public uint Level;
    public uint X;
    public uint Y;
    public BodyChunk[]? Children;
    public MeshId MeshId;
}