using Armature.Scene;
using Armature.Scene.Components;
using Clay.Scene.Components;

namespace Clay.Scene;

public sealed class CelestialSceneLoader
{
    public Dictionary<uint, Entity> Load(SceneDef scene, World world)
    {
        var frameToEntity = new Dictionary<uint, Entity>();

        // first pass: create frames
        foreach (var def in scene.Definitions)
        {
            switch (def)
            {
                case FrameDef frameDef:
                    LoadFrame(frameDef, world, frameToEntity);
                    break;
            }
        }

        // second pass: assign parents
        foreach (var def in scene.Definitions)
        {
            switch (def)
            {
                case FrameDef frameDef:
                    LinkFrame(frameDef, world, frameToEntity);
                    break;
            }
        }

        return frameToEntity;
    }

    private Entity LoadFrame(FrameDef frameDef, World world, Dictionary<uint, Entity> frameToEntity)
    {
        var entity = world.CreateEntity();
        world.AddComponent(entity, new NameComponent
        {
            Name = frameDef.Name
        });
        
        if (frameDef.Body is { } body)
            world.AddComponent(entity, new CelestialComponent { Id = body.Id, Radius = body.Radius });
        
        var resolved = new FrameResolvedComponent();

        switch (frameDef.Translation)
        {
            case FixedOffsetDef f:
                resolved.Offset = f.Offset;
                break;
            case OrbitDef:
                throw new NotImplementedException("Orbit frames");
            case DrivenTranslationDef:
                world.AddComponent(entity, new FrameDrivenTranslationMarker());
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        switch (frameDef.Rotation)
        {
            case FixedRotationDef f:
                resolved.Orientation = f.Orientation;
                break;
            case SpinDef s:
                world.AddComponent(entity,
                    new FrameSpinComponent { Period = s.PeriodSeconds, Tilt = double.DegreesToRadians(s.TiltDegrees) });
                break;
            case DrivenRotationDef:
                world.AddComponent(entity, new FrameDrivenRotationMarker());
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        world.AddComponent(entity, resolved);

        if (frameToEntity.ContainsKey(frameDef.Id))
            throw new InvalidOperationException($"Duplicate frame id ({frameDef.Id}) from '{frameDef.Name}'");

        frameToEntity[frameDef.Id] = entity;

        return entity;
    }

    private void LinkFrame(FrameDef frameDef, World world, Dictionary<uint, Entity> frameToEntity)
    {
        if (frameDef.ParentId is not { } parentId)
        {
            world.AddComponent(frameToEntity[frameDef.Id], new FrameLinkComponent { Parent = Entity.Invalid });
            return;
        }

        if (frameDef.Id == parentId)
            throw new InvalidOperationException($"Frame with id {frameDef.Id} cannot be parented to itself");

        if (!frameToEntity.TryGetValue(parentId, out var parent))
            throw new InvalidOperationException($"Invalid frame parent id ({parentId}) from '{frameDef.Name}'");

        world.AddComponent(frameToEntity[frameDef.Id], new FrameLinkComponent { Parent = parent });
    }
}