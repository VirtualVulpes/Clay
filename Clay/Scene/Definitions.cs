using Armature.Scene;
using Brutal.Numerics;
using Clay.Scene.Components;

namespace Clay.Scene;

public sealed record CelestialDef : IComponentDef
{
    public int Id;
    public double3 Position;
    public double Radius;
    public float Tilt;
    public float Period;

    public void Apply(World world, Entity entity, IAssetResolver assets)
    {
        world.AddComponent(entity,
            new CelestialComponent { Id = Id, Position = Position, Radius = Radius, Tilt = Tilt, RotationPeriod = Period });
    }
}