using Armature.Scene;
using Armature.Scene.Components;
using Brutal.Numerics;
using Clay.Scene.Components;
using Clay.Utility;

namespace Clay.Scene;

public sealed class CelestialSceneLoader
{
    private readonly IAssetResolver _assets;

    public CelestialSceneLoader(IAssetResolver assets)
    {
        _assets = assets;
    }

    public Dictionary<string, Entity> Load(SceneDef scene, World world)
    {
        var containerOf = new Dictionary<string, string>();
        var frameDefs = FlattenFrames(scene, containerOf);
        var sorted = FrameGraph.SortParentsFirst(frameDefs);

        var frameToEntity = new Dictionary<string, Entity>();

        // create initial frame links
        foreach (var (def, depth) in sorted)
        {
            var entity = LoadFrame(def, world);
            frameToEntity[def.Name] = entity;

            var parent = def.ParentName is { } pName ? frameToEntity[pName] : Entity.Invalid;
            world.AddComponent(entity, new FrameLinkComponent { Parent = parent, Depth = depth });
        }

        // link each centered frame to its body-fixed child
        foreach (var (def, _) in sorted)
        {
            if (def.Body is null || def.ParentName is not { } pName)
                continue;

            var bodyFixed = frameToEntity[def.Name];
            var centered = frameToEntity[pName];

            if (world.HasComponent<CelestialComponent>(centered))
                throw new InvalidOperationException($"Frame of '{def.Name}' is parented to another body-fixed frame");

            if (world.HasComponent<BodyFrameLinkComponent>(centered))
                throw new InvalidOperationException($"Centered frame of '{def.Name}' already has a body-fixed child");

            world.AddComponent(centered, new BodyFrameLinkComponent { BodyFixed = bodyFixed });
        }

        // set parents in scene hierarchy
        foreach (var (childName, containerName) in containerOf)
        {
            if (!frameToEntity.TryGetValue(childName, out var child) ||
                !frameToEntity.TryGetValue(containerName, out var container))
                throw new InvalidOperationException(
                    $"Missing entity while setting scene parent from frame {childName} (container {containerName})");

            world.AddComponent(child, new ParentComponent { Parent = container });
        }

        // resolve pending frames
        foreach (var item in world.Query<FrameStateComponent, FramePendingComponent>())
        {
            if (!frameToEntity.TryGetValue(item.C2.Frame, out var frame))
                throw new InvalidOperationException($"Frame '{item.C2.Frame}' does not exist");
                
            item.C1.Frame = frame;
            world.TryRemoveComponent<FramePendingComponent>(item.Entity);
        }
        
        return frameToEntity;
    }

    private Entity LoadFrame(FrameDef frameDef, World world)
    {
        var entity = world.CreateEntity();

        world.AddComponent(entity, new NameComponent
        {
            Name = frameDef.Name
        });

        if (frameDef.Body is { } body)
            body.Apply(world, entity, _assets);

        var frameLocal = new FrameLocalComponent { Offset = double3.Zero, Orientation = doubleQuat.Identity };
        var frameWorld = new FrameWorldComponent { Position = double3.Zero, Orientation = doubleQuat.Identity };

        switch (frameDef.Translation)
        {
            case FixedOffsetDef f:
                frameLocal.Offset = f.Offset;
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
                frameLocal.Orientation = f.Orientation;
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

        world.AddComponent(entity, frameLocal);
        world.AddComponent(entity, frameWorld);

        return entity;
    }

    private List<FrameDef> FlattenFrames(SceneDef scene, Dictionary<string, string> containerOf)
    {
        var result = new List<FrameDef>();

        foreach (var def in scene.Definitions)
            if (def is FrameDef frame)
                Flatten(frame, null, result, containerOf);

        return result;
    }

    private void Flatten(FrameDef frame, string? containerName, List<FrameDef> result, Dictionary<string, string> containerOf)
    {
        var parentName = frame.ParentName ?? containerName;
        result.Add(frame with { ParentName = parentName, Children = null });

        if (containerName is { } cName)
            containerOf[frame.Name] = cName;

        if (frame.Children is null) return;

        foreach (var child in frame.Children)
            Flatten(child, frame.Name, result, containerOf);
    }
}