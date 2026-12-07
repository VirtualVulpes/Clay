using Armature.Scene;
using Brutal.Numerics;
using Clay.Scene.Components;

namespace Clay.Scene;

public sealed record FrameDef : ISceneDef
{
    public string Name;
    public string? ParentName;
    public TranslationDef Translation = new FixedOffsetDef(double3.Zero);
    public RotationDef Rotation = new FixedRotationDef(doubleQuat.Identity);
    public CelestialDef? Body = null;
    public FrameDef[]? Children = null;
}

public sealed record CelestialDef : IComponentDef
{
    public uint Id;
    public double Radius;
    public double SoiRadius;

    public void Apply(World world, Entity entity, IAssetResolver assets)
    {
        world.AddComponent(entity,
            new CelestialComponent { Id = Id, Radius = Radius, SoiRadius = SoiRadius });
    }
}

public abstract record TranslationDef;

public sealed record FixedOffsetDef(double3 Offset) : TranslationDef;

public sealed record OrbitDef : TranslationDef; // TODO: finish

public sealed record DrivenTranslationDef : TranslationDef;

public abstract record RotationDef;

public sealed record FixedRotationDef(doubleQuat Orientation) : RotationDef;

public sealed record SpinDef(double TiltDegrees, double PeriodSeconds, double PhaseDegrees = 0) : RotationDef;

public sealed record DrivenRotationDef : RotationDef;

public sealed record FrameStateDef : IComponentDef
{
    public string Frame;

    // local
    public double3 Position;
    public doubleQuat Orientation = doubleQuat.Identity;

    public void Apply(World world, Entity entity, IAssetResolver assets)
    {
        world.AddComponent(entity,
            new FrameStateComponent
            {
                Frame = Entity.Invalid, PendingFrame = Entity.Invalid, Position = Position, Orientation = Orientation
            });
        world.AddComponent(entity, new FramePendingComponent { Frame = Frame });
    }
}