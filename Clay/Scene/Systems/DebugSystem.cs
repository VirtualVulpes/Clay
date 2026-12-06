using Armature.Editor;
using Armature.Scene;
using Armature.Scene.Components;
using Armature.Scene.Systems;
using Clay.Debug;
using Clay.Scene.Components;

namespace Clay.Scene.Systems;

public class DebugSystem : ISystem
{
    private readonly World _world;
    private readonly CameraSystem _camera;
    private readonly CelestialDebug _debug;

    public DebugSystem(World world, CameraSystem camera, CelestialDebug debug)
    {
        _world = world;
        _camera = camera;
        _debug = debug;
    }

    public void Update(float deltaTime)
    {
        if (!_debug.ShowAxes) return;

        var cameraPos = _world.GetComponent<TransformComponent>(_camera.ActiveCamera).Position;

        foreach (var item in _world.Query<FrameWorldComponent>())
        {
            if (_world.TryGetComponent<CelestialComponent>(item.Entity, out var c))
                Gizmos.Axes(item.C1.Position, item.C1.Orientation, c.Radius * 2.0, 2e5f);
            else
                Gizmos.Axes(item.C1.Position, item.C1.Orientation, (item.C1.Position - cameraPos).Length() * 0.2, 2e5f);
        }
    }
}