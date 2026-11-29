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
    public static floatQuat ToFloat(doubleQuat q) => new floatQuat((float)q.X, (float)q.Y, (float)q.Z, (float)q.W);

    // reversed-z with infinite far plane
    public static float4x4 CreatePerspectiveFieldOfView(float fov, float aspectRatio, float nearPlane)
    {
        var matrix = new float4x4();

        var f = 1.0f / float.Tan(fov / 2.0f);

        matrix.M11 = f / aspectRatio;
        matrix.M22 = f;
        matrix.M34 = -1.0f;
        matrix.M43 = nearPlane;

        return matrix;
    }
}