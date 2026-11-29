using Armature.Core;
using Armature.Editor;
using Armature.Scene;
using Armature.Scene.Systems;
using Brutal.Numerics;
using Clay.Debug;
using Clay.Planet;

namespace Clay.Rendering;

public sealed class BodyRenderSystem : ISystem
{
    private readonly World _world;
    private readonly BodySystem _bodySystem;
    private readonly SimulationTime _time;
    private readonly CameraController _cameraController;
    private readonly PlanetDebug _debug;

    private const float SplitFactor = 2.0f;
    private const float MergeFactor = 2.5f;
    private const int MaxLevel = 28;

    private Frustum _frustum;

    public PlanetSceneData Scene { get; } = new();

    public BodyRenderSystem(World world, BodySystem bodySystem, SimulationTime time, CameraController cameraController,
        PlanetDebug debug)
    {
        _world = world;
        _bodySystem = bodySystem;
        _time = time;
        _cameraController = cameraController;
        _debug = debug;
    }

    public void BuildCelestialBodies(double3 cameraPos, in Frustum frustum)
    {
        _frustum = frustum;
        _debug.LeavesEmitted = _debug.LeavesCulledHorizon = _debug.LeavesCulledFrustum = 0;

        var query = _world.Query<CelestialBodyComponent>();

        if (Scene.Bodies.Length < query.MaxCount)
            Array.Resize(ref Scene.Bodies, int.Max(query.MaxCount, 16));

        if (Scene.Chunks.Length == 0)
            Array.Resize(ref Scene.Chunks, 16);

        Scene.BodyCount = 0;
        Scene.ChunkCount = 0;

        var nearestAltitude = double.MaxValue;

        foreach (var item in query)
        {
            var id = item.C1.Id;
            var pos = item.C1.Position;
            var radius = item.C1.Radius;

            var turns = (_time.Elapsed / item.C1.RotationPeriod) % 1.0;
            var spinAngle = turns * 2.0 * double.Pi;
            var spin = doubleQuat.CreateFromAxisAngle(double3.UnitY, spinAngle);
            var tilt = doubleQuat.CreateFromAxisAngle(double3.UnitZ, item.C1.Tilt);
            var q = spin * tilt;

            var qInv = doubleQuat.Conjugate(q);
            var camLocal = double3.Transform(cameraPos - pos, qInv);

            var d = camLocal.Length();
            var camDir = camLocal / d;
            var horizonAngle = Math.Acos(Math.Min(1.0, radius / d));

            var altitude = camLocal.Length() - radius;
            if (altitude < nearestAltitude) nearestAltitude = altitude;

            var startIndex = Scene.ChunkCount;
            var chunkCount = 0;
            foreach (var chunk in _bodySystem.Chunks[id])
            {
                var chunkDir = chunk.Position / radius;
                var angle = Math.Acos(Math.Clamp(double3.Dot(camDir, chunkDir), -1, 1));
                var chunkAngle = chunk.BoundingRadius / radius;
                var isHidden = angle - chunkAngle > horizonAngle;

                if (!_debug.FreezeLod)
                    UpdateNode(chunk, camLocal, radius, item.C1.Id, isHidden);
                chunkCount += WalkChunks(chunk, cameraPos, pos, q, camLocal, isHidden);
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

        _cameraController.SpeedMultiplier = float.Clamp((float)nearestAltitude, 1.0f, float.MaxValue);
    }

    private void UpdateNode(BodyChunk chunk, double3 camLocal, double radius, int bodyId, bool isHidden)
    {
        var size = chunk.BoundingRadius;
        var dist = double.Max(0.0, double3.Distance(chunk.Position, camLocal) - size);

        if (chunk.Children == null)
        {
            if (!isHidden && dist < size * SplitFactor && chunk.Level < MaxLevel)
                _bodySystem.IncreaseLod(chunk, radius, bodyId);
            return;
        }

        if (dist > size * MergeFactor)
        {
            _bodySystem.DecreaseLod(chunk);
            return;
        }

        foreach (var c in chunk.Children)
            UpdateNode(c, camLocal, radius, bodyId, isHidden);
    }

    private int WalkChunks(BodyChunk chunk, double3 cameraPos, double3 bodyPos, doubleQuat q, double3 camLocal,
        bool isHidden)
    {
        if (isHidden)
        {
            _debug.LeavesCulledHorizon++;
            return 0;
        }

        var rel = MathEx.ToFloat(bodyPos + double3.Transform(chunk.Position, q) - cameraPos);

        if (_debug.FrustumCulling && !_frustum.IntersectsSphere(rel, (float)chunk.BoundingRadius))
        {
            _debug.LeavesCulledFrustum++;
            return 0;
        }

        if (chunk.Children == null)
        {
            if (Scene.Chunks.Length == Scene.ChunkCount)
                Array.Resize(ref Scene.Chunks, Scene.Chunks.Length * 2);

            Scene.Chunks[Scene.ChunkCount++] = new ChunkRenderObject
            {
                Position = rel,
                MeshId = chunk.MeshId,
                Face = chunk.Face,
                Level = chunk.Level
            };
            _debug.LeavesEmitted++;
            return 1;
        }

        var chunkCount = 0;
        foreach (var child in chunk.Children)
            chunkCount += WalkChunks(child, cameraPos, bodyPos, q, camLocal, isHidden);

        return chunkCount;
    }
}