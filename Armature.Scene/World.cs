using Armature.Scene.Components;
using CommunityToolkit.HighPerformance;

namespace Armature.Scene;

public sealed partial class World
{
    private readonly List<uint> _generations = [];
    private readonly Stack<EntityId> _freeIds = [];

    private readonly List<Entity> _aliveEntities = [];
    private readonly List<uint> _denseIndexBySlot = [];

    private readonly Dictionary<Type, IComponentPool> _componentPools = [];

    public ReadOnlySpan<Entity> AliveEntities => _aliveEntities.AsSpan();

    public Entity CreateEntity()
    {
        uint generation = 1;

        if (!_freeIds.TryPop(out var id))
        {
            id = new EntityId((uint)_generations.Count);
            _generations.Add(generation);
            _denseIndexBySlot.Add((uint)_aliveEntities.Count);
        }
        else
        {
            generation = _generations[(int)id.Value];
            _denseIndexBySlot[(int)id.Value] = (uint)_aliveEntities.Count;
        }

        var entity = new Entity
        {
            Id = id,
            Generation = generation
        };

        _aliveEntities.Add(entity);

        return entity;
    }

    private void RemoveEntity(Entity entity)
    {
        if (!IsEntityAlive(entity)) return;

        var denseIndex = _denseIndexBySlot[(int)entity.Id.Value];
        var lastIndex = _aliveEntities.Count - 1;

        if (denseIndex != lastIndex)
        {
            var moved = _aliveEntities[lastIndex];
            _aliveEntities[(int)denseIndex] = moved;
            _denseIndexBySlot[(int)moved.Id.Value] = denseIndex;
        }

        _denseIndexBySlot[(int)entity.Id.Value] = EntityId.Invalid.Value;
        _aliveEntities.RemoveAt(lastIndex);

        foreach (var pool in _componentPools.Values)
            pool.Remove(entity);

        _generations[(int)entity.Id.Value]++;
        _freeIds.Push(entity.Id);
    }

    public void DestroyEntity(Entity entity)
    {
        var toDestroy = new List<Entity>();
        Collect(entity, toDestroy);
        foreach (var e in toDestroy)
            RemoveEntity(e);
    }

    public void DestroyEntities(ReadOnlySpan<Entity> entities)
    {
        var toDestroy = new List<Entity>();

        foreach (var entity in entities)
        {
            Collect(entity, toDestroy);
        }

        foreach (var e in toDestroy)
            RemoveEntity(e);
    }

    private void Collect(Entity e, List<Entity> result)
    {
        result.Add(e);
        foreach (var item in Query<ParentComponent>())
        {
            if (item.C1.Parent == e)
                Collect(item.Entity, result);
        }
    }

    public bool IsEntityAlive(Entity entity)
    {
        return entity.Id != EntityId.Invalid
               && entity.Id.Value < _generations.Count
               && _generations[(int)entity.Id.Value] == entity.Generation;
    }

    private void ValidateEntity(Entity entity)
    {
        if (!IsEntityAlive(entity))
            throw new InvalidOperationException($"Invalid or destroyed entity {entity}");
    }

    public ComponentPool<T> GetPool<T>() where T : struct
    {
        var type = typeof(T);

        if (!_componentPools.TryGetValue(type, out var pool))
        {
            pool = new ComponentPool<T>();
            _componentPools.Add(type, pool);
        }

        return (ComponentPool<T>)pool;
    }

    public void AddComponent<T>(Entity entity, T component) where T : struct
    {
        ValidateEntity(entity);
        GetPool<T>().Add(entity, component);
    }

    public bool HasComponent<T>(Entity entity) where T : struct
    {
        ValidateEntity(entity);
        return GetPool<T>().Has(entity);
    }
    
    public bool TryGetComponent<T>(Entity entity, out T component) where T : struct
    {
        component = default;
        if (entity == Entity.Invalid) return false;
        
        ValidateEntity(entity);

        if(GetPool<T>().Has(entity))
        {
            component = GetComponent<T>(entity);
            return true;
        }

        return false;
    }

    public ref T GetComponent<T>(Entity entity) where T : struct
    {
        ValidateEntity(entity);
        return ref GetPool<T>().Get(entity);
    }

    public bool TryRemoveComponent<T>(Entity entity) where T : struct
    {
        ValidateEntity(entity);
        return GetPool<T>().Remove(entity);
    }
}