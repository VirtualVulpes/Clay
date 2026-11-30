using Brutal.Numerics;

namespace Clay.Rendering;

public class CelestialRenderObject
{
    public float3 Position; // camera-relative
    public int ChunkIndex;
    public int ChunkCount;
    public floatQuat Rotation;
    public float3 ToSun;
}