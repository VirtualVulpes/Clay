using Brutal.Numerics;

namespace Clay.Scene.Components;

public record struct CelestialComponent
{
    public int Id;
    public double3 Position; // parent relative
    public double Radius;
    public float Tilt;
    public float RotationPeriod;
}