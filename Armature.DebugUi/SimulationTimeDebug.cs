using Armature.Core;
using Brutal.ImGuiApi;

namespace Armature.DebugUi;

public static class SimulationTimeDebug
{
    public static unsafe void Draw(SimulationTime time)
    {
        ImGui.Begin("Simulation Time"u8);
        ImGui.Text($"Real Elapsed: {time.RealElapsed:F3}");
        ImGui.Text($"Elapsed: {time.Elapsed:F3}");
        ImGui.Text($"Frame Count: {time.FrameCount}");
        fixed (double* p = &time.TimeScale)
            ImGui.DragScalar("Time Scale"u8, ImGuiDataType.Double, p, 0.05f, format: "%.3f"u8);
        ImGui.End();
    }
}