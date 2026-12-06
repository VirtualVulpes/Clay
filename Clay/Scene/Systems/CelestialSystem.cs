using Armature.Rendering.Meshes;
using Armature.Scene;
using Armature.Scene.Systems;
using Clay.Celestial;
using Clay.Scene.Components;
using Clay.Utility;

namespace Clay.Scene.Systems;

public sealed class CelestialSystem : ISystem
{
    private readonly World _world;
    private readonly MeshManager _meshes;

    private CelestialChunk[][] _chunks = [];

    public ReadOnlySpan<CelestialChunk[]> Chunks => _chunks.AsSpan();

    public CelestialSystem(World world, MeshManager meshes)
    {
        _world = world;
        _meshes = meshes;
    }

    public void IncreaseLod(CelestialChunk chunk, double radius)
    {
        if (chunk.Level >= 28)
            return;

        var f = chunk.Face;
        var l = chunk.Level + 1;
        var x = chunk.X * 2;
        var y = chunk.Y * 2;

        chunk.Children =
        [
            CreateChunk(f, l, x, y, radius),
            CreateChunk(f, l, x + 1, y, radius),
            CreateChunk(f, l, x, y + 1, radius),
            CreateChunk(f, l, x + 1, y + 1, radius)
        ];
    }

    public void DecreaseLod(CelestialChunk chunk)
    {
        RetireChildren(chunk);
    }

    private void RetireChildren(CelestialChunk chunk)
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
        foreach (var item in _world.Query<CelestialComponent>())
        {
            CreateChunks(item.C1);
        }
    }

    public void CreateChunks(CelestialComponent c)
    {
        if (_chunks.Length <= c.Id) Array.Resize(ref _chunks, int.Max(16, _chunks.Length * 2));

        _chunks[c.Id] =
        [
            CreateChunk(Face.Front, 0, 0, 0, c.Radius),
            CreateChunk(Face.Right, 0, 0, 0, c.Radius),
            CreateChunk(Face.Back, 0, 0, 0, c.Radius),
            CreateChunk(Face.Left, 0, 0, 0, c.Radius),
            CreateChunk(Face.Top, 0, 0, 0, c.Radius),
            CreateChunk(Face.Bottom, 0, 0, 0, c.Radius)
        ];
    }

    public CelestialChunk CreateChunk(Face face, uint level, uint x, uint y, double radius)
    {
        var mesh = CelestialMeshGen.CreateChunkMesh(face, level, x, y, radius, out var maxOffset);

        return new CelestialChunk
        {
            Face = face,
            Level = level,
            X = x,
            Y = y,
            Children = null,
            Position = CelestialMeshGen.GetChunkPosition(face, level, x, y, radius),
            BoundingRadius = maxOffset,
            MeshId = _meshes.AddMesh(mesh)
        };
    }
}