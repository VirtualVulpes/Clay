using Armature.Core;
using Armature.Scene;
using Armature.Scene.Systems;
using Brutal.Numerics;
using Clay.Scene.Components;

namespace Clay.Scene.Systems;

public sealed class FrameSystem : ISystem
{
    private readonly World _world;
    private readonly SimulationTime _time;

    private readonly List<(Entity, uint)> byDepth = [];

    public FrameSystem(World world, SimulationTime time)
    {
        _world = world;
        _time = time;
    }

    public void Update(float deltaTime)
    {
        byDepth.Clear();
        
        foreach (var item in _world.Query<FrameLinkComponent, FrameLocalComponent, FrameWorldComponent>())
        {
            CalculateOrientation(item.Entity, ref item.C2);
            byDepth.Add((item.Entity, item.C1.Depth));
        }

        byDepth.Sort((a, b) => a.Item2.CompareTo(b.Item2));

        CalculateWorld();
    }

    private void CalculateOrientation(Entity frame, ref FrameLocalComponent local)
    {
        if (_world.TryGetComponent<FrameSpinComponent>(frame, out var c))
        {
            var tilt = doubleQuat.CreateFromAxisAngle(double3.UnitZ, c.Tilt);
            local.Orientation = tilt;
            if (c.Period != 0)
            {
                var turns = (_time.Elapsed / c.Period) % 1.0;
                var spinAngle = turns * 2.0 * double.Pi;
                var spin = doubleQuat.CreateFromAxisAngle(double3.UnitY, spinAngle);

                local.Orientation = tilt * spin;
            }
        }
    }

    private void CalculateWorld()
    {
        foreach (var (entity, _) in byDepth)
        {
            var link = _world.GetComponent<FrameLinkComponent>(entity);
            var local = _world.GetComponent<FrameLocalComponent>(entity);
            ref var world = ref _world.GetComponent<FrameWorldComponent>(entity);

            if (link.Parent == Entity.Invalid)
            {
                world.Position = local.Offset;
                world.Orientation = local.Orientation;
                continue;
            }

            var pWorld = _world.GetComponent<FrameWorldComponent>(link.Parent);

            world.Position = pWorld.Position + pWorld.Orientation * local.Offset;
            world.Orientation = doubleQuat.NormalizeOrZero(pWorld.Orientation * local.Orientation);
        }
    }
}