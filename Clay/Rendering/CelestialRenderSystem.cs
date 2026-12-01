using Armature.Core;
using Armature.Editor;
using Armature.Scene;
using Armature.Scene.Systems;
using Brutal.Numerics;
using Clay.Debug;
using Clay.Celestial;
using Clay.Scene.Components;
using Clay.Scene.Systems;

namespace Clay.Rendering;

public sealed class CelestialRenderSystem : ISystem
{
    private readonly World _world;
    private readonly CelestialSystem _celestialSystem;
    private readonly SimulationTime _time;
    private readonly CameraController _cameraController;
    private readonly CelestialDebug _debug;

    private const double SplitFactor = 2.0;
    private const double MergeFactor = 2.5;
    private const int MaxLevel = 28;

    private Frustum _frustum;
    private bool _inRange;

    private readonly struct HorizonData
    {
        public readonly double3 CameraDir;
        public readonly double HorizonAngle;
        public readonly bool Enabled;

        public HorizonData(double3 camLocal, double radius)
        {
            var d = camLocal.Length();
            Enabled = d > radius + 0.001;
            CameraDir = Enabled ? camLocal / d : default;
            HorizonAngle = Enabled ? double.Acos(double.Min(1.0, radius / d)) + 0.02 : 0;
        }
    }

    public CelestialSceneData Scene { get; } = new();

    public CelestialRenderSystem(World world, CelestialSystem celestialSystem, SimulationTime time,
        CameraController cameraController,
        CelestialDebug debug)
    {
        _world = world;
        _celestialSystem = celestialSystem;
        _time = time;
        _cameraController = cameraController;
        _debug = debug;
    }

    public void BuildCelestialBodies(double3 cameraPos, in Frustum frustum)
    {
        _frustum = frustum;
        _debug.LeavesEmitted = _debug.LeavesCulledHorizon = _debug.LeavesCulledFrustum = 0;

        var query = _world.Query<CelestialComponent>();

        if (Scene.Bodies.Length < query.MaxCount)
            Array.Resize(ref Scene.Bodies, int.Max(query.MaxCount, 16));

        if (Scene.Chunks.Length == 0)
            Array.Resize(ref Scene.Chunks, 16);

        Scene.BodyCount = 0;
        Scene.ChunkCount = 0;

        var nearestAltitude = double.MaxValue;
        CelestialComponent? nearestBody = null;

        foreach (var item in query)
        {
            var id = item.C1.Id;
            var pos = item.C1.Position;
            var radius = item.C1.Radius;

            var q = doubleQuat.Identity;
            if (item.C1.RotationPeriod != 0)
            {
                var turns = (_time.Elapsed / item.C1.RotationPeriod) % 1.0;
                var spinAngle = turns * 2.0 * double.Pi;
                var spin = doubleQuat.CreateFromAxisAngle(double3.UnitY, spinAngle);
                var tilt = doubleQuat.CreateFromAxisAngle(double3.UnitZ, item.C1.Tilt);
                q = spin * tilt;
            }

            var qInv = doubleQuat.Conjugate(q);
            var camLocal = double3.Transform(cameraPos - pos, qInv);

            var altitude = camLocal.Length() - radius;
            if (altitude < nearestAltitude)
            {
                nearestAltitude = altitude;
                nearestBody = item.C1;
            }

            var horizon = new HorizonData(camLocal, radius);

            var startIndex = Scene.ChunkCount;
            var chunkCount = 0;
            foreach (var chunk in _celestialSystem.Chunks[id])
            {
                if (!_debug.FreezeLod)
                    UpdateNode(chunk, camLocal, radius, horizon);
                chunkCount += WalkChunks(chunk, cameraPos, pos, q, horizon, radius);
            }

            var bodyPos = pos - cameraPos;
            var toSun = double3.NormalizeOrZero(double3.Zero - pos);
            Scene.Bodies[Scene.BodyCount++] = new CelestialRenderObject
            {
                Position = MathEx.ToFloat(bodyPos),
                ChunkIndex = startIndex,
                ChunkCount = chunkCount,
                Rotation = MathEx.ToFloat(q),
                ToSun = MathEx.ToFloat(toSun)
            };
            
            // surface-local axes
            if (_debug.ShowAxes)
                Gizmos.Axes(pos, double4x4.CreateFromQuaternion(q), radius * 2, 200000);
        }

        _cameraController.SpeedMultiplier = float.Clamp((float)nearestAltitude, 1.0f, float.MaxValue);
        if (nearestBody is { } body)
        {
            if (nearestAltitude < body.Radius * 0.18 && _inRange || nearestAltitude < body.Radius * 0.15 && !_inRange)
            {
                _cameraController.SetUpDirection(MathEx.ToFloat(double3.NormalizeOrZero(cameraPos - body.Position)));
                _inRange = true;
            }
            else
            {
                _inRange = false;
            }
        }

        _debug.Altitude = nearestAltitude;
    }

    private void UpdateNode(CelestialChunk chunk, double3 camLocal, double radius, in HorizonData horizon)
    {
        var size = chunk.BoundingRadius;
        var dist = double.Max(0.0, double3.Distance(chunk.Position, camLocal) - size);

        if (chunk.Children == null)
        {
            if (!IsHidden(chunk, horizon, radius) && dist < size * SplitFactor && chunk.Level < MaxLevel)
                _celestialSystem.IncreaseLod(chunk, radius);
            return;
        }

        if (dist > size * MergeFactor)
        {
            _celestialSystem.DecreaseLod(chunk);
            return;
        }

        foreach (var c in chunk.Children)
            UpdateNode(c, camLocal, radius, horizon);
    }

    private int WalkChunks(CelestialChunk chunk, double3 cameraPos, double3 bodyPos, doubleQuat q,
        in HorizonData horizon, double radius)
    {
        if (IsHidden(chunk, horizon, radius))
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
            chunkCount += WalkChunks(child, cameraPos, bodyPos, q, horizon, radius);

        return chunkCount;
    }

    private bool IsHidden(CelestialChunk chunk, in HorizonData horizon, double radius)
    {
        if (!_debug.HorizonCulling || !horizon.Enabled) return false;

        var chunkDir = double3.NormalizeOrZero(chunk.Position);
        var angle = Math.Acos(Math.Clamp(double3.Dot(horizon.CameraDir, chunkDir), -1, 1));
        var chunkAngle = double.Asin(double.Min(1, chunk.BoundingRadius / radius));
        var isHidden = angle - chunkAngle > horizon.HorizonAngle;

        return isHidden;
    }
}