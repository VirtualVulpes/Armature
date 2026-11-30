using Armature.Core;
using Armature.Scene.Components;
using Brutal.Numerics;

namespace Armature.Scene;

public static class TransformExtensions
{
    public static float4x4 GetWorldRenderMatrix(World world, Entity entity, double3 cameraPos) =>
        GetRenderMatrix(GetWorldTransform(world, entity), cameraPos);

    public static TransformComponent GetWorldTransform(World world, Entity entity)
    {
        var local = world.GetComponent<TransformComponent>(entity);
        
        if (!world.HasComponent<ParentComponent>(entity))
            return local;
        
        var parent = GetWorldTransform(world, world.GetComponent<ParentComponent>(entity).Parent);

        return new TransformComponent
        {
            Position = parent.Position + double3.Transform(local.Position * MathEx.ToDouble(parent.Scale), MathEx.ToDouble(parent.Rotation)),
            Rotation = local.Rotation * parent.Rotation,
            Scale = local.Scale * parent.Scale
        };
    }
    
    public static float4x4 GetRenderMatrix(TransformComponent transform, double3 cameraPos)
    {
        return float4x4.CreateScale(transform.Scale) *
               float4x4.CreateFromQuaternion(transform.Rotation) *
               float4x4.CreateTranslation(MathEx.ToFloat(transform.Position - cameraPos));
    }

    public static void MoveLocal(ref TransformComponent transform, float3 delta)
    {
        transform.Position += MathEx.ToDouble(Right(transform) * delta.X + Up(transform) * delta.Y + Forward(transform) * delta.Z);
    }

    public static void RotateLocal(ref TransformComponent transform, float3 axis, float angle)
    {
        transform.Rotation = floatQuat.Normalize(transform.Rotation * floatQuat.CreateFromAxisAngle(axis, angle));
    }

    public static void RotateWorld(ref TransformComponent transform, float3 axis, float angle)
    {
        transform.Rotation = floatQuat.Normalize(floatQuat.CreateFromAxisAngle(axis, angle) * transform.Rotation);
    }

    public static float3 Forward(TransformComponent transform) => transform.Rotation * -float3.UnitZ;
    
    public static float3 Right(TransformComponent transform) => transform.Rotation * float3.UnitX;
    
    public static float3 Up(TransformComponent transform) => transform.Rotation * float3.UnitY;
}