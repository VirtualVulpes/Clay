using Armature.Core;
using Brutal.Numerics;

namespace Clay.Celestial;

public class CelestialChunk
{
    public double3 Position;
    public double BoundingRadius;
    public Face Face;
    public uint Level;
    public uint X;
    public uint Y;
    public CelestialChunk[]? Children;
    public MeshId MeshId;
}