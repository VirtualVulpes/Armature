using Brutal.Numerics;

namespace Armature.Scene;

public readonly struct Frustum
{
    private readonly float4 _left;
    private readonly float4 _right;
    private readonly float4 _top;
    private readonly float4 _bottom;
    private readonly float4 _near;

    private Frustum(float4 l, float4 r, float4 b, float4 t, float4 n)
    {
        _left = l;
        _right = r;
        _top = t;
        _bottom = b;
        _near = n;
    }

    public static Frustum FromViewProj(in float4x4 m)
    {
        var c1 = new float4(m.M11, m.M21, m.M31, m.M41);
        var c2 = new float4(m.M12, m.M22, m.M32, m.M42);
        var c3 = new float4(m.M13, m.M23, m.M33, m.M43);
        var c4 = new float4(m.M14, m.M24, m.M34, m.M44);

        var left = Normalize(c4 + c1);
        var right = Normalize(c4 - c1);
        var top = Normalize(c4 - c2);
        var bottom = Normalize(c4 + c2);
        var near = Normalize(c4 - c3);

        return new Frustum(left, right, bottom, top, near);
    }

    public bool IntersectsSphere(float3 center, float radius)
    {
        return Distance(_left, center) >= -radius &&
               Distance(_right, center) >= -radius &&
               Distance(_top, center) >= -radius &&
               Distance(_bottom, center) >= -radius &&
               Distance(_near, center) >= -radius;
    }

    private static float Distance(float4 p, float3 c) => p.X * c.X + p.Y * c.Y + p.Z * c.Z + p.W;

    private static float4 Normalize(float4 p)
    {
        var len = MathF.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z);
        return p / len;
    }
}