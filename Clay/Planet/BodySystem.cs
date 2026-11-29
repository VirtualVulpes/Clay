using Armature.Rendering.Meshes;
using Armature.Scene;
using Armature.Scene.Systems;
using CommunityToolkit.HighPerformance;

namespace Clay.Planet;

public sealed class BodySystem : ISystem
{
    private readonly World _world;
    private readonly MeshManager _meshes;

    private readonly List<BodyChunk[]> _chunks = [];

    public ReadOnlySpan<BodyChunk[]> Chunks => _chunks.AsSpan();
    
    public BodySystem(World world, MeshManager meshes)
    {
        _world = world;
        _meshes = meshes;
    }

    public void IncreaseLod(BodyChunk chunk, double radius, int bodyId)
    {
        if (chunk.Level >= 28)
            return;

        var f = chunk.Face;
        var l = chunk.Level + 1;
        var x = chunk.X * 2;
        var y = chunk.Y * 2;

        chunk.Children =
        [
            CreateBodyChunk(f, l, x, y, radius, bodyId),
            CreateBodyChunk(f, l, x + 1, y, radius, bodyId),
            CreateBodyChunk(f, l, x, y + 1, radius, bodyId),
            CreateBodyChunk(f, l, x + 1, y + 1, radius, bodyId)
        ];
    }

    public void DecreaseLod(BodyChunk chunk)
    {
        RetireChildren(chunk);
    }

    private void RetireChildren(BodyChunk chunk)
    {
        if (chunk.Children == null) return;

        foreach (var c in chunk.Children)
        {
            RetireChildren(c);
            _meshes.RemoveMesh(c.MeshId);
        }

        chunk.Children = null;
    }

    public void Start()
    {
        foreach (var item in _world.Query<CelestialBodyComponent>())
        {
            CreateChunks(item.C1);
        }
    }

    public void CreateChunks(CelestialBodyComponent c)
    {
        _chunks.Add([
            CreateBodyChunk(Face.Front, 0, 0, 0, c.Radius, c.Id),
            CreateBodyChunk(Face.Right, 0, 0, 0, c.Radius, c.Id),
            CreateBodyChunk(Face.Back, 0, 0, 0, c.Radius, c.Id),
            CreateBodyChunk(Face.Left, 0, 0, 0, c.Radius, c.Id),
            CreateBodyChunk(Face.Top, 0, 0, 0, c.Radius, c.Id),
            CreateBodyChunk(Face.Bottom, 0, 0, 0, c.Radius, c.Id)
        ]);
    }

    public BodyChunk CreateBodyChunk(Face face, uint level, uint x, uint y, double radius, int id)
    {
        var mesh = PlanetMeshGen.CreateChunkMesh(face, level, x, y, radius, out var maxOffset);

        return new BodyChunk
        {
            Face = face,
            Level = level,
            X = x,
            Y = y,
            Children = null,
            Position = PlanetMeshGen.GetChunkPosition(face, level, x, y, radius),
            BoundingRadius = maxOffset,
            MeshId = _meshes.AddMesh(mesh)
        };
    }
}