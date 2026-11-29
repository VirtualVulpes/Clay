using Armature.Core;
using Brutal.Numerics;
using Clay.Planet;

namespace Clay.Rendering;

public class ChunkRenderObject
{
    public float3 Position; // camera-relative
    public MeshId MeshId;
    // for debug coloring
    public Face Face;
    public uint Level;
}