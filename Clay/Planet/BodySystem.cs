using Armature.Core;
using Armature.Rendering.Meshes;
using Armature.Scene;
using Armature.Scene.Systems;
using Brutal.Numerics;
using CommunityToolkit.HighPerformance;

namespace Clay.Planet;

public sealed class BodySystem : ISystem
{
    private readonly World _world;
    private readonly MeshManager _meshes;

    // node key to mesh id
    private readonly Dictionary<ulong, MeshId> _meshIds = new();
    
    private readonly List<BodyChunk[]> _chunks = [];

    public ReadOnlySpan<BodyChunk[]> Chunks => _chunks.AsSpan();
    
    private static ulong BKey(BodyChunk chunk) => ((ulong)chunk.Face << 61) | ((ulong)chunk.Level << 56) |
                                                  ((ulong)chunk.X << 28) | ((ulong)chunk.Y << 0);

    public BodySystem(World world, MeshManager meshes)
    {
        _world = world;
        _meshes = meshes;
    }

    private void IncreaseLod(BodyChunk chunk)
    {
        if (chunk.Level >= 28)
            return;

        var f = chunk.Face;
        var l = chunk.Level + 1;
        var x = chunk.X * 2;
        var y = chunk.Y * 2;

        chunk.Children =
        [
            CreateBodyChunk(f, l, x, y),
            CreateBodyChunk(f, l, x + 1, y),
            CreateBodyChunk(f, l, x, y + 1),
            CreateBodyChunk(f, l, x + 1, y + 1)
        ];
    }
    
    private void DecreaseLod(BodyChunk chunk)
    {
        RetireSubtree(chunk);
    }

    private void RetireSubtree(BodyChunk chunk)
    {
        if (chunk.Children != null)
        {
            foreach (var child in chunk.Children)
            {
                RetireSubtree(child);
                _meshes.RemoveMesh(child.MeshId);
            }

            chunk.Children = null;
        }
    }

    public void Start()
    {
        foreach (var item in _world.Query<CelestialBodyComponent>())
        {
            CreateChunks();
        }
    }

    public void CreateChunks()
    {
        _chunks.Add([
            CreateBodyChunk(Face.Front, 0, 0, 0),
            CreateBodyChunk(Face.Right, 0, 0, 0),
            CreateBodyChunk(Face.Back, 0, 0, 0),
            CreateBodyChunk(Face.Left, 0, 0, 0),
            CreateBodyChunk(Face.Top, 0, 0, 0),
            CreateBodyChunk(Face.Bottom, 0, 0, 0)
        ]);
    }

    public BodyChunk CreateBodyChunk(Face face, uint level, uint x, uint y)
    {
        var chunk = new BodyChunk
        {
            Face = face,
            Level = level,
            X = x,
            Y = y,
            Children = null,
            Center = PlanetMeshGen.GetChunkPosition(face, level, x, y)
        };

        if (!_meshIds.ContainsKey(BKey(chunk)))
        {
            var meshId = _meshes.AddMesh(PlanetMeshGen.CreateChunkMesh(chunk.Face, chunk.Level, chunk.X, chunk.Y));
            _meshIds.Add(BKey(chunk), meshId);
        }

        chunk.MeshId = _meshIds[BKey(chunk)];

        return chunk;
    }
    
    public void Update(float deltaTime) { }
}