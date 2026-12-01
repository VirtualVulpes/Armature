using Armature.Core;
using Armature.Rendering.Meshes;
using Brutal.Numerics;

namespace Armature.Editor;

public static class Gizmos
{
    private enum Shape
    {
        Sphere,
        ArrowShaft,
        ArrowHead,
        Cube
    }

    private struct Cmd
    {
        public Shape Shape;
        public double3 Position;
        public float4x4 Local;
        public float3 Color;
    }

    private static Cmd[] _cmds = new Cmd[256];
    private static int _count;

    private static MeshManager _meshes;
    private static readonly MeshId[] _meshIds = new MeshId[Enum.GetNames<Shape>().Length];
    private static double3 _cameraPos;

    public static float3 Color = new(1.0f);

    private static void Push(Shape s, double3 pos, float4x4 local)
    {
        if (_count == _cmds.Length) Array.Resize(ref _cmds, _count * 2);
        _cmds[_count++] = new Cmd
        {
            Shape = s,
            Position = pos,
            Local = local,
            Color = Color
        };
    }

    private static void PushOriented(Shape s, double3 pos, float3 d, float length, float thickness)
    {
        var z = -d;
        var helper = float.Abs(z.Y) < 0.99f ? new float3(0, 1, 0) : new float3(1, 0, 0);
        var x = float3.Normalize(float3.Cross(helper, z));
        var y = float3.Cross(z, x);

        x *= thickness;
        y *= thickness;
        z *= length;

        Push(s, pos, new float4x4(
            x.X, x.Y, x.Z, 0,
            y.X, y.Y, y.Z, 0,
            z.X, z.Y, z.Z, 0,
            0, 0, 0, 1
        ));
    }

    internal static void Init(MeshManager meshes)
    {
        _meshes = meshes;
        _meshIds[(int)Shape.Sphere] = _meshes.GetMeshId("sphere");
        _meshIds[(int)Shape.ArrowShaft] = _meshes.GetMeshId("arrow_shaft");
        _meshIds[(int)Shape.ArrowHead] = _meshes.GetMeshId("arrow_head");
        _meshIds[(int)Shape.Cube] = _meshes.GetMeshId("cube");
    }

    private static MeshId MeshIdFor(Shape s) => _meshIds[(int)s];

    internal static void BeginFrame(double3 cameraPos) => _cameraPos = cameraPos;

    public static void Sphere(double3 center, float radius)
        => Push(Shape.Sphere, center, float4x4.CreateScale(radius));

    public static void Arrow(double3 start, double3 end, float thickness = 1.0f)
    {
        var delta = end - start;
        var len = (float)delta.Length();
        if (len < 1e-6f) return;

        var dd = delta / len;
        var d = MathEx.ToFloat(delta / len);

        var headLength = float.Min(thickness, len * 0.5f);
        var shaftLength = len - headLength;

        const double maxLength = 1e5;

        var count = (int)double.Floor(shaftLength / maxLength);
        var lastLen = (float)(shaftLength % maxLength);

        for (var i = 0; i < count; i++)
        {
            PushOriented(Shape.ArrowShaft, start + dd * i * maxLength, d, (float)maxLength, thickness);
        }

        PushOriented(Shape.ArrowShaft, start + dd * count * maxLength, d, lastLen, thickness);
        PushOriented(Shape.ArrowHead, start + dd * shaftLength, d, headLength, thickness);
    }

    public static void Cube(double3 center, float sideLength)
        => Push(Shape.Cube, center, float4x4.CreateScale(sideLength));

    public static void Axes(double3 pos, in double4x4 rot, double length = 1.0f, float thickness = 1.0f)
    {
        var x = new double3(rot.M11, rot.M12, rot.M13);
        var y = new double3(rot.M21, rot.M22, rot.M23);
        var z = new double3(rot.M31, rot.M32, rot.M33);

        var saved = Color;
        Color = new float3(1.0f, 0.0f, 0.0f);
        Arrow(pos, pos + double3.NormalizeOrZero(x) * length, thickness);
        Color = new float3(0.0f, 1.0f, 0.0f);
        Arrow(pos, pos + double3.NormalizeOrZero(y) * length, thickness);
        Color = new float3(0.0f, 0.0f, 1.0f);
        Arrow(pos, pos + double3.NormalizeOrZero(z) * length, thickness);
        Color = saved;
    }

    internal static void Build(GizmoSceneData scene)
    {
        if (scene.Gizmos.Length < _count)
            Array.Resize(ref scene.Gizmos, int.Max(_count, scene.Gizmos.Length * 2));

        for (var i = 0; i < _count; i++)
        {
            ref var c = ref _cmds[i];
            var rel = MathEx.ToFloat(c.Position - _cameraPos);
            scene.Gizmos[i] = new GizmoRenderObject
            {
                Model = c.Local * float4x4.CreateTranslation(rel),
                Color = c.Color,
                Mesh = _meshes.GetGpuMesh(MeshIdFor(c.Shape))
            };
        }

        scene.GizmoCount = _count;
        _count = 0;
    }
}