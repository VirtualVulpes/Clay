using Armature.Scene;
using Armature.Scene.Components;
using Brutal.Numerics;
using Clay.Scene.Components;
using Clay.Utility;

namespace Clay.Scene;

public sealed class CelestialSceneLoader
{
    private IAssetResolver _assets;

    public CelestialSceneLoader(IAssetResolver assets)
    {
        _assets = assets;
    }

    public Dictionary<uint, Entity> Load(SceneDef scene, World world)
    {
        var containerOf = new Dictionary<uint, uint>();
        var frameDefs = FlattenFrames(scene, containerOf);
        var sorted = FrameGraph.SortParentsFirst(frameDefs);

        var frameToEntity = new Dictionary<uint, Entity>();

        foreach (var (def, depth) in sorted)
        {
            var entity = LoadFrame(def, world);
            frameToEntity[def.Id] = entity;

            var parent = def.ParentId is { } pId ? frameToEntity[pId] : Entity.Invalid;
            world.AddComponent(entity, new FrameLinkComponent { Parent = parent, Depth = depth });
        }

        // link each centered frame to its body-fixed child
        foreach (var (def, _) in sorted)
        {
            if (def.Body is null || def.ParentId is not { } pId)
                continue;

            var bodyFixed = frameToEntity[def.Id];
            var centered = frameToEntity[pId];

            if (world.HasComponent<CelestialComponent>(centered))
                throw new InvalidOperationException($"Centered frame of '{def.Name}' already has a body-fixed child");

            if (world.HasComponent<BodyFrameLinkComponent>(centered))
                throw new InvalidOperationException($"Centered frame of '{def.Name}' already has a body-fixed child");

            world.AddComponent(centered, new BodyFrameLinkComponent { BodyFixed = bodyFixed });
        }

        // set parents in scene hierarchy
        foreach (var (childId, containerId) in containerOf)
        {
            if (!frameToEntity.TryGetValue(childId, out var child) ||
                !frameToEntity.TryGetValue(containerId, out var container))
                throw new InvalidOperationException(
                    $"Missing entity while setting scene parent from frame {childId} (container {containerId})");

            world.AddComponent(child, new ParentComponent { Parent = container });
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

    private List<FrameDef> FlattenFrames(SceneDef scene, Dictionary<uint, uint> containerOf)
    {
        var result = new List<FrameDef>();

        foreach (var def in scene.Definitions)
            if (def is FrameDef frame)
                Flatten(frame, null, result, containerOf);

        return result;
    }

    private void Flatten(FrameDef frame, uint? containerId, List<FrameDef> result, Dictionary<uint, uint> containerOf)
    {
        var parentId = frame.ParentId ?? containerId;
        result.Add(frame with { ParentId = parentId, Children = null });

        if (containerId is { } cId)
            containerOf[frame.Id] = cId;

        if (frame.Children is null) return;

        foreach (var child in frame.Children)
            Flatten(child, frame.Id, result, containerOf);
    }
}