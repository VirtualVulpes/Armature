using Armature.Core;
using Armature.Input;
using Armature.Scene;
using Armature.Scene.Components;
using Brutal.GlfwApi;
using Brutal.Numerics;

namespace Armature.Editor;

public class CameraController
{
    private readonly World _world;
    private readonly InputManager _input;
    private readonly CameraSystem _cameraSystem;
    
    private float3 _up;

    private const float Sensitivity = 0.001f;

    public float SpeedMultiplier = 1.0f;

    public CameraController(InputManager input, World world, CameraSystem cameraSystem)
    {
        _world = world;
        _input = input;
        _cameraSystem = cameraSystem;
    }

    public void Update(float deltaTime)
    {
        if (_input.InputMode != InputMode.CameraControl) return;

        // Camera selection
        if (_input.InputMode == InputMode.CameraControl)
        {
            if (_input.IsKeyPressed(GlfwKey.RightBracket))
                _cameraSystem.NextCamera();
            else if (_input.IsKeyPressed(GlfwKey.LeftBracket))
                _cameraSystem.PreviousCamera();
        }

        ref var transform = ref _world.GetComponent<TransformComponent>(_cameraSystem.ActiveCamera);
        ref var camera = ref _world.GetComponent<CameraComponent>(_cameraSystem.ActiveCamera);

        // Camera movement
        var movement = float3.Zero;

        if (_input.IsKeyDown(GlfwKey.W))
            movement += float3.UnitZ;
        if (_input.IsKeyDown(GlfwKey.S))
            movement -= float3.UnitZ;
        if (_input.IsKeyDown(GlfwKey.A))
            movement -= float3.UnitX;
        if (_input.IsKeyDown(GlfwKey.D))
            movement += float3.UnitX;
        if (_input.IsKeyDown(GlfwKey.Space))
            movement += float3.UnitY;
        if (_input.IsKeyDown(GlfwKey.LeftControl))
            movement -= float3.UnitY;

        TransformExtensions.MoveLocal(ref transform,
            float3.NormalizeOrZero(movement) * deltaTime * camera.Speed * SpeedMultiplier);

        // Camera rotation
        var mouseDelta = _input.CursorDelta;

        camera.Yaw -= (float)mouseDelta.X * Sensitivity;
        camera.Pitch = float.Clamp(camera.Pitch - (float)mouseDelta.Y * Sensitivity, float.DegreesToRadians(-89.0f),
            float.DegreesToRadians(89.0f));

        var oldFrame = camera.Frame;

        var currentUp = float3.Transform(float3.UnitY, camera.Frame);
        var cosAngle = float3.Dot(currentUp, _up);
        var delta = ShortestArcRotation(currentUp, _up, camera.Frame);
        const float tau = 0.2f;
        delta = floatQuat.Slerp(floatQuat.Identity, delta, 1 - float.Exp(-deltaTime / tau));
        var newFrame = floatQuat.NormalizeOrZero(delta * camera.Frame);
        
        if (cosAngle < float.Cos(float.DegreesToRadians(2.0f)))
        {
            var oldYaw = floatQuat.CreateFromAxisAngle(float3.UnitY, camera.Yaw);
            var oldPitch = floatQuat.CreateFromAxisAngle(float3.UnitX, camera.Pitch);
            var fwdBefore = float3.Transform(-float3.UnitZ, oldFrame * oldYaw * oldPitch);

            var local = float3.Transform(fwdBefore, floatQuat.Conjugate(newFrame));
            camera.Pitch = float.Clamp(float.Asin(float.Clamp(local.Y, -1.0f, 1.0f)),
                float.DegreesToRadians(-89.0f), float.DegreesToRadians(89.0f));
            camera.Yaw = float.Atan2(-local.X, -local.Z);
        }

        camera.Frame = newFrame;

        var yawRotation = floatQuat.CreateFromAxisAngle(float3.UnitY, camera.Yaw);
        var pitchRotation = floatQuat.CreateFromAxisAngle(float3.UnitX, camera.Pitch);

        transform.Rotation = camera.Frame * yawRotation * pitchRotation;
    }

    public void SetUpDirection(float3 up)
    {
        _up = up;
    }

    private floatQuat ShortestArcRotation(float3 from, float3 to, floatQuat frame)
    {
        var d = float3.Dot(from, to);

        if (d < -0.99999)
        {
            var axis = float3.Transform(float3.UnitX, frame);
            return new floatQuat(axis, 0.0f);
        }

        var xyz = float3.Cross(from, to);
        var w = 1 + d;

        return floatQuat.NormalizeOrZero(new floatQuat(xyz, w));
    }

    private void SetYawPitch()
    {
        var transform = _world.GetComponent<TransformComponent>(_cameraSystem.ActiveCamera);
        var camera = _world.GetComponent<CameraComponent>(_cameraSystem.ActiveCamera);
        var localRotation = floatQuat.Inverse(camera.Frame) * transform.Rotation;
        var (yaw, pitch) = TransformUtility.GetYawPitch(localRotation);
        camera.Yaw = yaw;
        camera.Pitch = pitch;
    }
}