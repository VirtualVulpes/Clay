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

    public FrameSystem(World world, SimulationTime time)
    {
        _world = world;
        _time = time;
    }

    public void Update(float deltaTime)
    {
        foreach (var item in _world.Query<FrameLinkComponent, FrameResolvedComponent>())
        {
            CalculateOrientation(item.Entity, ref item.C2);
        }
    }

    private void CalculateOrientation(Entity frame, ref FrameResolvedComponent resolved)
    {
        if (_world.TryGetComponent<FrameSpinComponent>(frame, out var c))
        {
            var tilt = doubleQuat.CreateFromAxisAngle(double3.UnitZ, c.Tilt);
            resolved.Orientation = tilt;
            if (c.Period != 0)
            {
                var turns = (_time.Elapsed / c.Period) % 1.0;
                var spinAngle = turns * 2.0 * double.Pi;
                var spin = doubleQuat.CreateFromAxisAngle(double3.UnitY, spinAngle);
            
                resolved.Orientation = tilt * spin;
            }
        }
    }
}