using Brutal.ImGuiApi;

namespace Clay.Debug;

public sealed class PlanetDebug
{
    public bool FreezeLod;
    public bool IsWireframe;
    public bool FrustumCulling;
    
    public int LeavesEmitted;
    public int LeavesCulledHorizon;
    public int LeavesCulledFrustum;
    
    public void Draw()
    {
        ImGui.Begin("Planet Debug"u8);
        ImGui.Checkbox("Freeze LOD"u8, ref FreezeLod);
        ImGui.Checkbox("Wireframe"u8, ref IsWireframe);
        ImGui.Checkbox("Frustum Culling"u8, ref FrustumCulling);
        ImGui.Text($"Horizon Culls: {LeavesCulledHorizon}");
        ImGui.Text($"Frustum Culls: {LeavesCulledFrustum}");
        ImGui.Text($"Leaves Emitted: {LeavesEmitted}");
        ImGui.End();
    }
}