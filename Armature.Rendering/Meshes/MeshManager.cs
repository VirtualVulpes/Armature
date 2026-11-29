using Armature.Core;
using Armature.Vulkan;
using Brutal.VulkanApi.Vma;

namespace Armature.Rendering.Meshes;

public sealed class MeshManager : IDisposable
{
    private uint _nextId;
    private readonly VmaAllocator _allocator;

    private readonly Dictionary<MeshId, GpuMesh> _gpuMeshes = new();
    private readonly Dictionary<string, MeshId> _names = new();
    private readonly Dictionary<MeshId, string> _namesReverse = new();

    private readonly Queue<(ulong Frame, GpuMesh Mesh)> _pendingDelete = new();
    private ulong _frame;

    public MeshManager(VmaAllocator allocator)
    {
        _allocator = allocator;
    }

    public MeshId AddMesh(string name, Mesh mesh)
    {
        var meshId = new MeshId(_nextId++);

        _names.Add(name, meshId);
        _namesReverse.Add(meshId, name);

        UploadMesh(meshId, mesh);

        return meshId;
    }

    public MeshId AddMesh(Mesh mesh)
    {
        var meshId = new MeshId(_nextId++);
        UploadMesh(meshId, mesh);
        return meshId;
    }

    public bool RemoveMesh(MeshId id)
    {
        var removed = false;
        if (_gpuMeshes.Remove(id, out var gpu))
        {
            _pendingDelete.Enqueue((_frame, gpu));
            removed = true;
        }
        
        if (_namesReverse.Remove(id, out var name))
            _names.Remove(name);

        return removed;
    }

    private void UploadMesh(MeshId meshId, Mesh mesh)
    {
        _gpuMeshes.Add(meshId, GpuMesh.Create(_allocator, mesh.Vertices, mesh.Indices));
    }
    
    public GpuMesh GetGpuMesh(MeshId meshId) => _gpuMeshes[meshId];
    public MeshId GetMeshId(string name) => _names[name];

    public void CollectGarbage(ulong frame)
    {
        _frame = frame;
        while (_pendingDelete.TryPeek(out var p) && frame >= p.Frame + RenderConstants.MaxFramesInFlight)
        {
            _pendingDelete.Dequeue();
            p.Mesh.Dispose();
        }
    }
    
    public void Dispose()
    {
        while (_pendingDelete.TryDequeue(out var p)) p .Mesh.Dispose();

        foreach (var mesh in _gpuMeshes.Values)
        {
            mesh.Dispose();
        }
    }
}