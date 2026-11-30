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
    private readonly InputManager _inputManager;
    private readonly CameraSystem _cameraSystem;

    private float _yaw;
    private float _pitch;

    private floatQuat _frame = floatQuat.Identity;
    private float3 _up;

    private const float Sensitivity = 0.001f;

    public float SpeedMultiplier = 1.0f;

    public CameraController(InputManager inputManager, World world, CameraSystem cameraSystem)
    {
        _world = world;
        _inputManager = inputManager;
        _cameraSystem = cameraSystem;

        SetYawPitch();
    }

    public void Update(float deltaTime)
    {
        if (_inputManager.InputMode != InputMode.CameraControl) return;

        // Camera selection
        if (_inputManager.IsKeyPressed(GlfwKey.RightBracket))
        {
            _cameraSystem.NextCamera();
            SetYawPitch();
        }
        else if (_inputManager.IsKeyPressed(GlfwKey.LeftBracket))
        {
            _cameraSystem.PreviousCamera();
            SetYawPitch();
        }

        ref var transform = ref _world.GetComponent<TransformComponent>(_cameraSystem.ActiveCamera);
        ref var camera = ref _world.GetComponent<CameraComponent>(_cameraSystem.ActiveCamera);

        // Camera movement
        var movement = float3.Zero;

        if (_inputManager.IsKeyDown(GlfwKey.W))
            movement += float3.UnitZ;
        if (_inputManager.IsKeyDown(GlfwKey.S))
            movement -= float3.UnitZ;
        if (_inputManager.IsKeyDown(GlfwKey.A))
            movement -= float3.UnitX;
        if (_inputManager.IsKeyDown(GlfwKey.D))
            movement += float3.UnitX;
        if (_inputManager.IsKeyDown(GlfwKey.Space))
            movement += float3.UnitY;
        if (_inputManager.IsKeyDown(GlfwKey.LeftControl))
            movement -= float3.UnitY;

        TransformExtensions.MoveLocal(ref transform,
            float3.NormalizeOrZero(movement) * deltaTime * camera.Speed * SpeedMultiplier);

        // Camera rotation
        var mouseDelta = _inputManager.CursorDelta;

        _yaw -= (float)mouseDelta.X * Sensitivity;
        _pitch = float.Clamp(_pitch - (float)mouseDelta.Y * Sensitivity, float.DegreesToRadians(-89.0f),
            float.DegreesToRadians(89.0f));

        var oldFrame = _frame;

        var currentUp = float3.Transform(float3.UnitY, _frame);
        var cosAngle = float3.Dot(currentUp, _up);
        var delta = ShortestArcRotation(currentUp, _up);
        const float tau = 0.2f;
        delta = floatQuat.Slerp(floatQuat.Identity, delta, 1 - float.Exp(-deltaTime / tau));
        var newFrame = floatQuat.NormalizeOrZero(delta * _frame);

        var abrupt = cosAngle < float.Cos(float.DegreesToRadians(2.0f));

        if (abrupt)
        {
            var oldYaw = floatQuat.CreateFromAxisAngle(float3.UnitY, _yaw);
            var oldPitch = floatQuat.CreateFromAxisAngle(float3.UnitX, _pitch);
            var fwdBefore = float3.Transform(-float3.UnitZ, oldFrame * oldYaw * oldPitch);

            var local = float3.Transform(fwdBefore, floatQuat.Conjugate(newFrame));
            _pitch = float.Clamp(float.Asin(float.Clamp(local.Y, -1.0f, 1.0f)),
                float.DegreesToRadians(-89.0f), float.DegreesToRadians(89.0f));
            _yaw = float.Atan2(-local.X, -local.Z);
        }

        _frame = newFrame;

        var yawRotation = floatQuat.CreateFromAxisAngle(float3.UnitY, _yaw);
        var pitchRotation = floatQuat.CreateFromAxisAngle(float3.UnitX, _pitch);

        transform.Rotation = _frame * yawRotation * pitchRotation;
    }

    public void SetUpDirection(float3 up)
    {
        _up = up;
    }

    private floatQuat ShortestArcRotation(float3 from, float3 to)
    {
        var d = float3.Dot(from, to);

        if (d < -0.99999)
        {
            var axis = float3.Transform(float3.UnitX, _frame);
            return new floatQuat(axis, 0.0f);
        }

        var xyz = float3.Cross(from, to);
        var w = 1 + d;

        return floatQuat.NormalizeOrZero(new floatQuat(xyz, w));
    }

    private void SetYawPitch()
    {
        var transform = _world.GetComponent<TransformComponent>(_cameraSystem.ActiveCamera);
        var localRotation = floatQuat.Inverse(_frame) * transform.Rotation;
        var (yaw, pitch) = TransformUtility.GetYawPitch(localRotation);
        _yaw = yaw;
        _pitch = pitch;
    }
}