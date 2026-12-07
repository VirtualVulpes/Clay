using Armature.Editor;
using Brutal.ImGuiApi;
using Clay.Scene.Components;

namespace Clay.EditorEx;

public static class InspectorEx
{
    public static void Register(Inspector inspector)
    {
        inspector.Register<CelestialComponent>("Celestial Body", DrawCelestialBody);
        inspector.Register<FrameLocalComponent>("Local State", DrawFrameLocal);
        inspector.Register<FrameWorldComponent>("World State", DrawFrameWorld);
        inspector.Register<FrameSpinComponent>("Frame Spin", DrawFrameSpin);
        inspector.Register<FrameLinkComponent>("Frame Link", DrawFrameLink);
        inspector.Register<FrameStateComponent>("Frame State", DrawFrameState);
    }

    private static void DrawCelestialBody(ref CelestialComponent c)
    {
        ImGui.Text($"Id: {c.Id}");
        ImGui.Text($"Radius (km): {(c.Radius / 1000.0):N2}");
        
        if (double.IsPositiveInfinity(c.SoiRadius))
            ImGui.Text("SOI Radius (km): Infinite"u8);
        else
            ImGui.Text($"SOI Radius (km): {(c.SoiRadius / 1000.0):N2}");
    }
    
    private static void DrawFrameLocal(ref FrameLocalComponent c)
    {
        ImGui.Text($"Offset: {c.Offset:E2}");
        ImGui.Text($"Orientation: {c.Orientation:F3}");
    }
    
    private static void DrawFrameWorld(ref FrameWorldComponent c)
    {
        ImGui.Text($"Position: {c.Position:E2}");
        ImGui.Text($"Orientation: {c.Orientation:F3}");
    }

    private static unsafe void DrawFrameSpin(ref FrameSpinComponent c)
    {
        fixed (double* t = &c.Tilt)
            ImGui.DragScalar("Tilt"u8, ImGuiDataType.Double, t, 0.05f, format: "%.3f"u8);
        fixed (double* p = &c.Period)
            ImGui.DragScalar("Period"u8, ImGuiDataType.Double, p, 0.5f, format: "%.3f"u8);
    }
    
    private static void DrawFrameLink(ref FrameLinkComponent c)
    {
        ImGui.Text($"Parent: {c.Parent}");
        ImGui.Text($"Depth: {c.Depth}");
    }

    private static void DrawFrameState(ref FrameStateComponent c)
    {
        ImGui.Text($"Offset (km): {(c.Position / 1000):N2}");
        ImGui.Text($"Orientation: {c.Orientation:F3}");
        ImGui.Text($"Frame Entity: {c.Frame}");
    }
}