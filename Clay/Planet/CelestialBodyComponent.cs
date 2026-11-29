using Brutal.Numerics;

namespace Clay.Planet;

public record struct CelestialBodyComponent
{
    public int Id;
    public double3 Position; // parent relative
}