using Brutal.Numerics;

namespace Armature.Core;

public static class MathEx
{
    public static float3 ToFloat(double3 value)
    {
        return new float3((float)value.X, (float)value.Y, (float)value.Z);
    }
    
    public static double3 ToDouble(float3 value)
    {
        return new double3(value.X, value.Y, value.Z);
    }

    public static doubleQuat ToDouble(floatQuat q) => new doubleQuat(q.X, q.Y, q.Z, q.W);
}