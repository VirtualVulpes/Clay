using Brutal.Numerics;

namespace Clay.Scene.Components;

// relative to parent
public struct FrameResolvedComponent
{
    public double3 Offset;
    public doubleQuat Orientation;
}