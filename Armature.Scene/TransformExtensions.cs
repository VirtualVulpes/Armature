using Armature.Core;
using Armature.Scene.Components;
using Brutal.Numerics;

namespace Armature.Scene;

public static class TransformExtensions
{
    public static float4x4 GetWorldRenderMatrix(World world, Entity entity, double3 cameraPos)
    {
        var transform = world.GetComponent<TransformComponent>(entity);
        var localMatrix = GetRenderMatrix(transform, cameraPos);

        if (!world.HasComponent<ParentComponent>(entity))
            return localMatrix;

        var parent = world.GetComponent<ParentComponent>(entity).Parent;
        return localMatrix * GetWorldRenderMatrix(world, parent, cameraPos);
    }
    
    public static float4x4 GetRenderMatrix(TransformComponent transform, double3 cameraPos)
    {
        return float4x4.CreateScale(transform.Scale) *
               float4x4.CreateFromQuaternion(transform.Rotation) *
               float4x4.CreateTranslation(MathEx.ToFloat3(transform.Position - cameraPos));
    }

    public static void MoveLocal(ref TransformComponent transform, float3 delta)
    {
        transform.Position += MathEx.ToDouble3(Right(transform) * delta.X + float3.UnitY * delta.Y + Forward(transform) * delta.Z);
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
    
}