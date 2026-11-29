using Armature.Core;
using Armature.Vulkan;
using Brutal.VulkanApi.Vma;

namespace Armature.Rendering.Meshes;

public sealed class MeshManager : IDisposable
{
    private uint _nextId;
    private readonly VmaAllocator _allocator;

    private readonly Dictionary<MeshId, Mesh> _meshes = new();
    private readonly Dictionary<MeshId, GpuMesh> _gpuMeshes = new();
    private readonly Dictionary<string, MeshId> _names = new();
    private readonly Dictionary<MeshId, string> _namesReverse = new();

    public MeshManager(VmaAllocator allocator)
    {
        _allocator = allocator;
    }

    public MeshId AddMesh(string name, Mesh mesh)
    {
        var meshId = new MeshId(_nextId++);

        _meshes.Add(meshId, mesh);
        _names.Add(name, meshId);
        _namesReverse.Add(meshId, name);

        UploadMesh(meshId);

        return meshId;
    }

    public MeshId AddMesh(Mesh mesh)
    {
        var meshId = new MeshId(_nextId++);
        _meshes.Add(meshId, mesh);
        UploadMesh(meshId);
        return meshId;
    }

    // TODO: defer
    public bool RemoveMesh(MeshId id)
    {
        if (!_gpuMeshes.Remove(id, out var mesh)) return false;

        mesh.Dispose();
        _meshes.Remove(id);

        if (_namesReverse.TryGetValue(id, out var name))
        {
            _names.Remove(name);
            _namesReverse.Remove(id);
        }

        return true;
    }

    private void UploadMesh(MeshId meshId)
    {
        var mesh = _meshes[meshId];
        _gpuMeshes.Add(meshId, GpuMesh.Create(_allocator, mesh.Vertices, mesh.Indices));
    }

    public bool HasMesh(string name) => _names.ContainsKey(name);
    public bool HasMesh(MeshId id) => _meshes.ContainsKey(id);

    public Mesh GetMesh(MeshId meshId) => _meshes[meshId];
    public GpuMesh GetGpuMesh(MeshId meshId) => _gpuMeshes[meshId];
    public MeshId GetMeshId(string name) => _names[name];
    
    public void Dispose()
    {
        foreach (var mesh in _gpuMeshes.Values)
        {
            mesh.Dispose();
        }
    }
}