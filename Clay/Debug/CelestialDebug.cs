using Brutal.ImGuiApi;

namespace Clay.Debug;

public sealed class CelestialDebug
{
    public bool FreezeLod;
    public bool IsWireframe;
    public bool HorizonCulling = true;
    public bool FrustumCulling = true;
    public bool ShowAxes = false;
    
    public int LeavesEmitted;
    public int LeavesCulledHorizon;
    public int LeavesCulledFrustum;
    public double Altitude;
    
    public void Draw()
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
}