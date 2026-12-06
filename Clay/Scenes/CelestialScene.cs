using Armature.Scene;
using Brutal.Numerics;
using Clay.Scene;

namespace Clay.Scenes;

public static class CelestialScene
{
    public static SceneDef Create() => new(Name: "Celestial Body Scene",
        Definitions:
        [
            new FrameDef
            {
                Name = "Sun",
                Id = 0,
                ParentId = null,
                Body = new CelestialDef { Id = 0, Radius = 6.957e8 },
                Children =
                [
                    new FrameDef
                    {
                        Name = "Earth-Centered",
                        Id = 1,
                        Translation = new FixedOffsetDef(new double3(1e11, 0.0, 0.0)),
                        Children =
                        [
                            new FrameDef
                            {
                                Name = "Earth Body-Fixed",
                                Id = 2,
                                Rotation = new SpinDef(22.34, -300.0),
                                Body = new CelestialDef { Id = 1, Radius = 6.371e6 }
                            },
                            new FrameDef
                            {
                                Name = "Moon-Centered",
                                Id = 3,
                                Translation = new FixedOffsetDef(new double3(3.844e8, 0.0, 0.0)),
                                Children =
                                [
                                    new FrameDef
                                    {
                                        Name = "Moon Body-Fixed",
                                        Id = 4,
                                        Rotation = new SpinDef(1.53, 15.0),
                                        Body = new CelestialDef { Id = 2, Radius = 1.7374e6 }
                                    }
                                ]
                            }
                        ]
                    },
                ]
            },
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
                        Position = new double3(1e11 + 3e7, 0.5e6, 6e6),
                        Scale = new float3(0.2f, 0.2f, 0.2f)
                    },
                    new MeshDef("cube"),
                    new PipelineDef("Flat Color"),
                    new ColorDef(new float3(0.5f, 0.5f, 0.5f)),
                    new CameraDef()
                ]),
        ]);
}