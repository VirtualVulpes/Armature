using Brutal.Numerics;

namespace Armature.Scene.Components;

public struct CameraComponent
{
    public float AspectRatio;
    public float Fov;
    public float ZNear;
    public float ZFar;
    public float Speed;
    
    public float Yaw;
    public float Pitch;
    public floatQuat Frame;
}