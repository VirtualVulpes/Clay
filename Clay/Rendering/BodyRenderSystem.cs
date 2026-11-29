using Armature.Core;
using Armature.Scene;
using Armature.Scene.Systems;
using Brutal.Numerics;
using Clay.Planet;

namespace Clay.Rendering;

public sealed class BodyRenderSystem : ISystem
{
    private readonly World _world;
    private readonly BodySystem _bodySystem;

    public PlanetSceneData Scene { get; } = new();

    public BodyRenderSystem(World world, BodySystem bodySystem)
    {
        _world = world;
        _bodySystem = bodySystem;
    }

    public void BuildCelestialBodies(double3 cameraPos)
    {
        var query = _world.Query<CelestialBodyComponent>();

        if (Scene.Bodies.Length < query.MaxCount)
            Array.Resize(ref Scene.Bodies, int.Max(query.MaxCount, 16));
        
        if (Scene.Chunks.Length == 0)
            Array.Resize(ref Scene.Chunks, 16);
        
        Scene.BodyCount = 0;
        Scene.ChunkCount = 0;

        foreach (var item in query)
        {
            var id = item.C1.Id;

            var startIndex = Scene.ChunkCount;
            var chunkCount = 0;
            
            foreach (var chunk in _bodySystem.Chunks[id])
            {
                chunkCount += WalkChunks(chunk, cameraPos, item.C1.Position);
            }
                        
            Scene.Bodies[Scene.BodyCount++] = new PlanetRenderObject
            {
                Center = MathEx.ToFloat(item.C1.Position - cameraPos),
                ChunkIndex = startIndex,
                ChunkCount = chunkCount
            };
        }
    }

    private int WalkChunks(BodyChunk chunk, double3 cameraPos, double3 bodyPos)
    {
        if (chunk.Children == null)
        {
            if (Scene.Chunks.Length == Scene.ChunkCount)
                Array.Resize(ref Scene.Chunks, Scene.Chunks.Length * 2);
            
            Scene.Chunks[Scene.ChunkCount++] = new ChunkRenderObject
            {
                Position = MathEx.ToFloat(bodyPos + chunk.Center - cameraPos),
                MeshId = chunk.MeshId
            };

            return 1;
        }
        
        var chunkCount = 0;
        foreach (var child in chunk.Children)
        {
            chunkCount += WalkChunks(child, cameraPos, bodyPos);
        }
        
        return chunkCount;
    }
}