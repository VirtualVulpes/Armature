using Armature.Core;
using Armature.Rendering.Meshes;
using Armature.Scene.Systems;
using Brutal.Numerics;

namespace Armature.Editor;

public class WidgetRenderSystem : ISystem
{
    public WidgetSceneData Scene { get; } = new();
    private readonly MeshManager _meshes;

    public WidgetRenderSystem(MeshManager meshes)
    {
        _meshes = meshes;
    }

    public void BuildWidgets(double3 cameraPos)
    {
        Array.Resize(ref Scene.Widgets, 1);
        Scene.WidgetCount = 1;

        Scene.Widgets[0] = new WidgetRenderObject
        {
            Position = MathEx.ToFloat(double3.Zero - cameraPos),
            Mesh = _meshes.GetGpuMesh(_meshes.GetMeshId("sphere"))
        };
    }
}