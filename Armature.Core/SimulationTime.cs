namespace Armature.Core;

public sealed class SimulationTime
{
    public double Elapsed { get; private set; }
    public double RealElapsed { get; private set; }
    public ulong FrameCount { get; private set; }
    public double TimeScale = 1.0;

    public void Advance(float delta)
    {
        Elapsed += delta * TimeScale;
        RealElapsed += delta;
    }

    public void IncrementFrame() => FrameCount++;
}