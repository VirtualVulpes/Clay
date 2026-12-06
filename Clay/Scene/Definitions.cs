using Armature.Scene;
using Brutal.Numerics;
using Clay.Scene.Components;

namespace Clay.Scene;

public sealed record FrameDef(
    string Name,
    uint Id,
    uint? ParentId,
    TranslationDef Translation,
    RotationDef Rotation,
    CelestialDef? Body = null) : ISceneDef;

public sealed record CelestialDef : IComponentDef
{
    public uint Id;
    public double Radius;

    public void Apply(World world, Entity entity, IAssetResolver assets)
    {
        world.AddComponent(entity,
            new CelestialComponent { Id = Id, Radius = Radius });
    }
}

public abstract record TranslationDef;

public sealed record FixedOffsetDef(double3 Offset) : TranslationDef;

public sealed record OrbitDef() : TranslationDef; // TODO: finish

public sealed record DrivenTranslationDef : TranslationDef;

public abstract record RotationDef;

public sealed record FixedRotationDef(doubleQuat Orientation) : RotationDef;

public sealed record SpinDef(double TiltDegrees, double PeriodSeconds, double PhaseDegrees = 0) : RotationDef;

public sealed record DrivenRotationDef : RotationDef;