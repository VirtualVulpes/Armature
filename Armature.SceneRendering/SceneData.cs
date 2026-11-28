using Armature.Rendering;
using Brutal.Numerics;

namespace Armature.SceneRendering;

public sealed class SceneData
{
    public RenderObject[] Objects = [];
    public int ObjectCount;
    public GpuLight[] Lights = [];
    public int LightCount;
    public double3 CameraOrigin; // CPU only
    public GpuCamera Camera;

    public ReadOnlySpan<RenderObject> ObjectSpan => Objects.AsSpan(0, ObjectCount);
    public ReadOnlySpan<GpuLight> LightSpan => Lights.AsSpan(0, LightCount);
}