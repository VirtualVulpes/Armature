namespace Armature.Core;

public sealed class SimulationTime
{
    public double Elapsed { get; private set; }

    public void Advance(float delta)
    {
        Elapsed += delta;
    }
}