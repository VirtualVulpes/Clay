using Armature.Editor;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using Clay.Planet;

namespace Clay.EditorEx;

public static class InspectorEx
{
    public static void Register(Inspector inspector)
    {
        inspector.Register<CelestialBodyComponent>("Celestial Body", DrawCelestialBody);
    }

    private static unsafe void DrawCelestialBody(ref CelestialBodyComponent c)
    {
        ImGui.Text($"Id {c.Id}");
        fixed (double3* p = &c.Position)
            ImGui.DragScalarN("Position"u8, ImGuiDataType.Double, p, 3, 0.05f, format: "%.3f"u8);
        ImGui.DragFloat("Tilt"u8, ref c.Tilt, 0.05f);
        ImGui.DragFloat("Period"u8, ref c.RotationPeriod, 0.05f);
    }
}