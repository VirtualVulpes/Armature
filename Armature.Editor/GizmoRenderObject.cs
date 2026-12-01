using Armature.Vulkan;
using Brutal.Numerics;

namespace Armature.Editor;

public struct GizmoRenderObject
{
    public float4x4 Model;
    public float3 Color;
    public GpuMesh Mesh;
}