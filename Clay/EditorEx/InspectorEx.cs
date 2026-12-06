using Armature.Editor;
using Brutal.ImGuiApi;
using Clay.Scene.Components;

namespace Clay.EditorEx;

public static class InspectorEx
{
    public static void Register(Inspector inspector)
    {
        inspector.Register<CelestialComponent>("Celestial Body", DrawCelestialBody);
        inspector.Register<FrameResolvedComponent>("Resolved State", DrawFrameResolve);
        inspector.Register<FrameSpinComponent>("Frame Spin", DrawFrameSpin);
    }

    private static void DrawCelestialBody(ref CelestialComponent c)
    {
        ImGui.Text($"Id: {c.Id}");
        ImGui.Text($"Radius (km): {(c.Radius / 1000.0):N2}");
        // fixed (double3* p = &c.Position)
        //     ImGui.DragScalarN("Position"u8, ImGuiDataType.Double, p, 3, 0.05f, format: "%.3f"u8);
        //ImGui.DragFloat("Tilt"u8, ref c.Tilt, 0.05f);
        //ImGui.DragFloat("Period"u8, ref c.RotationPeriod, 0.05f);
    }
    
    private static void DrawFrameResolve(ref FrameResolvedComponent c)
    {
        ImGui.Text($"Offset: {c.Offset:E2}");
        ImGui.Text($"Orientation: {c.Orientation:F3}");
    }

    private static unsafe void DrawFrameSpin(ref FrameSpinComponent c)
    {
        fixed (double* t = &c.Tilt)
            ImGui.DragScalar("Tilt"u8, ImGuiDataType.Double, t, 0.05f, format: "%.3f"u8);
        fixed (double* p = &c.Period)
            ImGui.DragScalar("Period"u8, ImGuiDataType.Double, p, 0.5f, format: "%.3f"u8);
    }
}