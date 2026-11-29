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
    private readonly SimulationTime _time;
    
    private const float SplitFactor = 2.0f;
    private const float MergeFactor = 2.5f;
    private const int MaxLevel = 28;

    public PlanetSceneData Scene { get; } = new();

    public BodyRenderSystem(World world, BodySystem bodySystem, SimulationTime time)
    {
        _world = world;
        _bodySystem = bodySystem;
        _time = time;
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
            var pos = item.C1.Position;

            var turns = (_time.Elapsed / item.C1.RotationPeriod) % 1.0;
            var spinAngle = turns * 2.0 * double.Pi;
            var spin = doubleQuat.CreateFromAxisAngle(double3.UnitY, spinAngle);
            var tilt = doubleQuat.CreateFromAxisAngle(double3.UnitZ, item.C1.Tilt);
            var q = spin * tilt;

            var qInv = doubleQuat.Conjugate(q);
            var camLocal = double3.Transform(cameraPos - pos, qInv);
            
            var startIndex = Scene.ChunkCount;
            var chunkCount = 0;
            foreach (var chunk in _bodySystem.Chunks[id])
            {
                UpdateNode(chunk, camLocal, item.C1.Radius, item.C1.Id);
                chunkCount += WalkChunks(chunk, cameraPos, pos, q, camLocal);
            }

            var bodyPos = pos - cameraPos;
            var toSun = double3.NormalizeOrZero(double3.Zero - pos);
            Scene.Bodies[Scene.BodyCount++] = new PlanetRenderObject
            {
                Position = MathEx.ToFloat(bodyPos),
                ChunkIndex = startIndex,
                ChunkCount = chunkCount,
                Rotation = MathEx.ToFloat(q),
                ToSun = MathEx.ToFloat(toSun)
            };
        }
    }

    private void UpdateNode(BodyChunk chunk, double3 camLocal, double radius, int bodyId)
    {
        var size = chunk.BoundingRadius;
        var dist = double.Max(0.0, double3.Distance(chunk.Position, camLocal) - size);

        if (chunk.Children == null)
        {
            if (dist < size * SplitFactor && chunk.Level < MaxLevel)
                _bodySystem.IncreaseLod(chunk, radius, bodyId);
            return;
        }

        if (dist > size * MergeFactor)
        {
            _bodySystem.DecreaseLod(chunk);
            return;
        }
        
        foreach (var c in chunk.Children)
            UpdateNode(c, camLocal, radius, bodyId);
    }

    private int WalkChunks(BodyChunk chunk, double3 cameraPos, double3 bodyPos, doubleQuat q, double3 camLocal)
    {
        if (chunk.Children == null)
        {
            if (Scene.Chunks.Length == Scene.ChunkCount)
                Array.Resize(ref Scene.Chunks, Scene.Chunks.Length * 2);

            Scene.Chunks[Scene.ChunkCount++] = new ChunkRenderObject
            {
                Position = MathEx.ToFloat(bodyPos + double3.Transform(chunk.Position, q) - cameraPos),
                MeshId = chunk.MeshId,
                Face = chunk.Face,
                Level = chunk.Level
            };

            return 1;
        }

        var chunkCount = 0;
        foreach (var child in chunk.Children)
        {
            chunkCount += WalkChunks(child, cameraPos, bodyPos, q, camLocal);
        }

        return chunkCount;
    }
}