namespace Armature.Rendering.Meshes;

public static class MeshLibrary
{
    public static void RegisterDefaults(MeshManager manager)
    {
        manager.AddMesh("plane", PrimitiveMeshes.Plane());
        manager.AddMesh("cube", PrimitiveMeshes.Cube());
        manager.AddMesh("arrow_shaft", PrimitiveMeshes.ArrowShaft());
        manager.AddMesh("arrow_head", PrimitiveMeshes.ArrowHead());
        manager.AddMesh("sphere", CubeSphere.CreateMesh(3));
        manager.AddMesh("sphere_low_res", CubeSphere.CreateMesh(1));
    }
}