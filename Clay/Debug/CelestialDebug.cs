using Armature.Editor;
using Armature.Scene;
using Brutal.ImGuiApi;
using Clay.Scene.Components;

namespace Clay.Debug;

public sealed class CelestialDebug
{
    public bool FreezeLod;
    public bool IsWireframe;
    public bool HorizonCulling = true;
    public bool FrustumCulling = true;
    public bool ShowAxes = true;
    
    public int LeavesEmitted;
    public int LeavesCulledHorizon;
    public int LeavesCulledFrustum;
    public double Altitude;

    private readonly World _world;
    private readonly CameraSystem _camera;

    public CelestialDebug(World world, CameraSystem camera)
    {
        _world = world;
        _camera = camera;
    }
    
    public void Draw()
    {
        DrawImGui();
        DrawGizmos();
    }

    private void DrawImGui()
    {
        ImGui.Begin("Celestial Body Debug"u8);
        ImGui.Checkbox("Freeze LOD"u8, ref FreezeLod);
        ImGui.Checkbox("Wireframe"u8, ref IsWireframe);
        ImGui.Checkbox("Horizon Culling"u8, ref HorizonCulling);
        ImGui.Checkbox("Frustum Culling"u8, ref FrustumCulling);
        ImGui.Checkbox("Show Axes"u8, ref ShowAxes);
        ImGui.Text($"Horizon Culls: {LeavesCulledHorizon}");
        ImGui.Text($"Frustum Culls: {LeavesCulledFrustum}");
        ImGui.Text($"Leaves Emitted: {LeavesEmitted}");
        var alt = Altitude;
        switch (alt)
        {
            case > 1000:
                ImGui.Text($"Altitude: {(Altitude / 1000.0):N0} km");
                break;
            default:
                ImGui.Text($"Altitude: {Altitude:F2} m");
                break;
        }
        ImGui.End();
    }

    private void DrawGizmos()
    {
        if (!ShowAxes) return;

        var cameraState = _world.GetComponent<FrameStateComponent>(_camera.ActiveCamera);
        var frameState = _world.GetComponent<FrameWorldComponent>(cameraState.Frame);

        var pos = frameState.Position + frameState.Orientation * cameraState.Position;
        
        foreach (var item in _world.Query<FrameWorldComponent>())
        {
            if (_world.TryGetComponent<CelestialComponent>(item.Entity, out var c))
                Gizmos.Axes(item.C1.Position, item.C1.Orientation, c.Radius * 2.0, 2e5f);
            else
                Gizmos.Axes(item.C1.Position, item.C1.Orientation, (item.C1.Position - pos).Length() * 0.2, 2e5f);
        }
    }
}