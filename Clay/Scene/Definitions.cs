using Armature.Scene;
using Brutal.Numerics;
using Clay.Planet;

namespace Clay.Scene;

public sealed record CelestialBodyDef : IComponentDef
{
    public int Id;
    public double3 Position;
    
    public void Apply(World world, Entity entity, IAssetResolver assets)
    {
        world.AddComponent(entity, new CelestialBodyComponent { Id = Id, Position = Position });
    }
}