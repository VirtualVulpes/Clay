using Armature.Scene;
using Brutal.Numerics;
using Clay.Scene;

namespace Clay.Scenes;

public static class CelestialScene
{
    public static SceneDef Create() => new(Name: "Celestial Body Scene",
        Definitions:
        [
            new EntityDef(Name: "Earth",
                Components:
                [
                    new CelestialDef
                        { Id = 1, Position = new double3(1e11, 0.0, 0.0), Radius = 6.4e6, Tilt = float.DegreesToRadians(22.34f), Period = -300.0f }
                ]),
            new EntityDef(Name: "Moon",
                Components:
                [
                    new CelestialDef
                        { Id = 0, Position = new double3(1e11 + 3e7, 0.0, 0.0), Radius = 1.7e6, Tilt = float.DegreesToRadians(1.53f), Period = 15.0f }
                ]),
            new EntityDef(Name: "Earth Camera",
                Components:
                [
                    new TransformDef
                    {
                        Position = new double3(1e11, 2e6, 1.5e7),
                        Scale = new float3(0.2f, 0.2f, 0.2f)
                    },
                    new MeshDef("cube"),
                    new PipelineDef("Flat Color"),
                    new ColorDef(new float3(0.5f, 0.5f, 0.5f)),
                    new CameraDef()
                ]),
            new EntityDef(Name: "Moon Camera",
                Components:
                [
                    new TransformDef
                    {
                        Position = new double3(1e11+3e7, 0.5e6, 6e6),
                        Scale = new float3(0.2f, 0.2f, 0.2f)
                    },
                    new MeshDef("cube"),
                    new PipelineDef("Flat Color"),
                    new ColorDef(new float3(0.5f, 0.5f, 0.5f)),
                    new CameraDef()
                ]),
        ]);
}