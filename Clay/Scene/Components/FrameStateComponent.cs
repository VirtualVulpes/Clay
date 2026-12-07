using Armature.Scene;
using Brutal.Numerics;

namespace Clay.Scene.Components;

public struct FrameStateComponent
{
    public Entity Frame;
    public Entity PendingFrame;
    // local
    public double3 Position;
    public doubleQuat Orientation;
}