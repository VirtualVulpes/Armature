using Armature.Rendering;
using Armature.Scene;
using Brutal.Numerics;

namespace Armature.SceneRendering;

public sealed class SceneData
{
    public RenderObject[] Objects = [];
    public int ObjectCount;
    public GpuLight[] Lights = [];
    public int LightCount;
    public double3 CameraOrigin; // CPU only
    public Frustum Frustum; // CPU only, camera-relative
    public GpuCamera Camera;

    public ReadOnlySpan<RenderObject> ObjectSpan => Objects.AsSpan(0, ObjectCount);
    public ReadOnlySpan<GpuLight> LightSpan => Lights.AsSpan(0, LightCount);
}