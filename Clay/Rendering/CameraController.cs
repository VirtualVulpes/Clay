using Armature.Core;
using Armature.Input;
using Armature.Scene;
using Armature.Scene.Components;
using Brutal.GlfwApi;
using Brutal.Numerics;
using Clay.Scene.Components;

namespace Clay.Rendering;

public class CameraController
{
    private readonly World _world;
    private readonly InputManager _input;
    private readonly CameraSystem _cameraSystem;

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
        // Camera selection
        if (_input.InputMode == InputMode.CameraControl)
        {
            if (_input.IsKeyPressed(GlfwKey.RightBracket))
                _cameraSystem.NextCamera();
            else if (_input.IsKeyPressed(GlfwKey.LeftBracket))
                _cameraSystem.PreviousCamera();
        }

        ref var frameState = ref _world.GetComponent<FrameStateComponent>(_cameraSystem.ActiveCamera);
        if (frameState.PendingFrame != Entity.Invalid) SetFrame(frameState.PendingFrame);

        ref var transform = ref _world.GetComponent<TransformComponent>(_cameraSystem.ActiveCamera);
        ref var camera = ref _world.GetComponent<CameraComponent>(_cameraSystem.ActiveCamera);

        if (_input.InputMode == InputMode.CameraControl)
        {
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

            var delta = MathEx.ToDouble(float3.NormalizeOrZero(movement) * deltaTime * camera.Speed * SpeedMultiplier);
            frameState.Position += frameState.Orientation *
                                   (double3.UnitX * delta.X + double3.UnitY * delta.Y + double3.UnitZ * -delta.Z);

            // Camera rotation
            var mouseDelta = _input.CursorDelta;

            camera.Yaw -= (float)mouseDelta.X * Sensitivity;
            camera.Pitch = float.Clamp(camera.Pitch - (float)mouseDelta.Y * Sensitivity, float.DegreesToRadians(-89.0f),
                float.DegreesToRadians(89.0f));
        }

        var newFrame = camera.Frame;

        if (TryGetUp(frameState, out var up))
        {
            var oldFrame = camera.Frame;

            var currentUp = float3.Transform(float3.UnitY, camera.Frame);
            var cosAngle = float3.Dot(currentUp, up);
            var arcDelta = ShortestArcRotation(currentUp, up, camera.Frame);
            const float tau = 0.2f;
            arcDelta = floatQuat.Slerp(floatQuat.Identity, arcDelta, 1 - float.Exp(-deltaTime / tau));
            newFrame = floatQuat.NormalizeOrZero(arcDelta * camera.Frame);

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
        }

        camera.Frame = newFrame;

        var yawRotation = floatQuat.CreateFromAxisAngle(float3.UnitY, camera.Yaw);
        var pitchRotation = floatQuat.CreateFromAxisAngle(float3.UnitX, camera.Pitch);

        frameState.Orientation = MathEx.ToDouble(camera.Frame * yawRotation * pitchRotation);

        if (frameState.Frame != Entity.Invalid)
        {
            var frame = _world.GetComponent<FrameWorldComponent>(frameState.Frame);
            transform.Position = frame.Position + frame.Orientation * frameState.Position;
            transform.Rotation = MathEx.ToFloat(frame.Orientation * frameState.Orientation);
        }
    }

    public void SetFrame(Entity frameEntity)
    {
        ref var state = ref _world.GetComponent<FrameStateComponent>(_cameraSystem.ActiveCamera);
        ref var camera = ref _world.GetComponent<CameraComponent>(_cameraSystem.ActiveCamera);

        state.PendingFrame = Entity.Invalid;

        if (frameEntity == state.Frame || !_world.TryGetComponent<FrameWorldComponent>(frameEntity, out var newFrame))
            return;

        var oldFrame = _world.GetComponent<FrameWorldComponent>(state.Frame);

        var worldPos = oldFrame.Position + oldFrame.Orientation * state.Position;

        var delta = doubleQuat.Inverse(newFrame.Orientation) * oldFrame.Orientation;

        state.Position = doubleQuat.Inverse(newFrame.Orientation) * (worldPos - newFrame.Position);
        state.Orientation = doubleQuat.NormalizeOrZero(delta * state.Orientation);
        state.Frame = frameEntity;

        camera.Frame = floatQuat.Normalize(MathEx.ToFloat(delta) * camera.Frame);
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
        var state = _world.GetComponent<FrameStateComponent>(_cameraSystem.ActiveCamera);
        ref var camera = ref _world.GetComponent<CameraComponent>(_cameraSystem.ActiveCamera);
        camera.Frame = floatQuat.Identity;
        var (yaw, pitch) = TransformUtility.GetYawPitch(MathEx.ToFloat(state.Orientation));
        camera.Yaw = yaw;
        camera.Pitch = pitch;
    }

    private bool TryGetUp(in FrameStateComponent state, out float3 up)
    {
        up = default;

        if (!_world.HasComponent<CelestialComponent>(state.Frame) ||
            _world.GetComponent<FrameLinkComponent>(state.Frame).Parent == Entity.Invalid)
            return false;

        var distance = state.Position.Length();
        if (distance < 1e-6)
            return false;

        up = MathEx.ToFloat(state.Position / distance);
        return true;
    }
}