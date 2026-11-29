using Armature.Core;
using Armature.Rendering;
using Armature.Rendering.Meshes;
using Brutal.Numerics;

namespace Clay.Planet;

public static class PlanetMeshGen
{
    private static readonly double3[] Origins =
    [
        new(-1.0f, -1.0f, 1.0f), // front
        new(1.0f, -1.0f, 1.0f), // right
        new(1.0f, -1.0f, -1.0f), // back
        new(-1.0f, -1.0f, -1.0f), // left
        new(-1.0f, 1.0f, 1.0f), // top
        new(-1.0f, -1.0f, -1.0f) // bottom
    ];

    private static readonly double3[] UDirections =
    [
        new(1.0f, 0.0f, 0.0f), // front
        new(0.0f, 0.0f, -1.0f), // right
        new(-1.0f, 0.0f, 0.0f), // back
        new(0.0f, 0.0f, 1.0f), // left
        new(1.0f, 0.0f, 0.0f), // top
        new(1.0f, 0.0f, 0.0f) // bottom
    ];

    private static readonly double3[] VDirections =
    [
        new(0.0f, 1.0f, 0.0f), // front
        new(0.0f, 1.0f, 0.0f), // right
        new(0.0f, 1.0f, 0.0f), // back
        new(0.0f, 1.0f, 0.0f), // left
        new(0.0f, 0.0f, -1.0f), // top
        new(0.0f, 0.0f, 1.0f) // bottom
    ];

    private const int VerticesPerSide = 33;
    private const int SquaresPerSide = VerticesPerSide - 1;

    private static uint[]? _indices;

    public static Mesh CreateChunkMesh(Face face, uint level, uint x, uint y, double radius, out double maxOffset)
    {
        var scale = 1.0 / double.Pow(2, level);
        
        var vertices = new Vertex[VerticesPerSide * VerticesPerSide];
        
        var nodeCenter = GetChunkPosition(face, level, x, y, radius);

        maxOffset = 0;
            
        for (var v = 0; v < VerticesPerSide; v++)
        {
            var vOffset = (double)v / (VerticesPerSide - 1);

            for (var u = 0; u < VerticesPerSide; u++)
            {
                var uOffset = (double)u / (VerticesPerSide - 1);

                var cubePos =
                    Origins[(int)face] +
                    2 * (x + uOffset) * UDirections[(int)face] * scale +
                    2 * (y + vOffset) * VDirections[(int)face] * scale;

                var xSq = cubePos.X * cubePos.X;
                var ySq = cubePos.Y * cubePos.Y;
                var zSq = cubePos.Z * cubePos.Z;

                var spherePos = new double3(
                    cubePos.X * double.Sqrt(1 - (ySq / 2) - (zSq / 2) + (ySq * zSq / 3)),
                    cubePos.Y * double.Sqrt(1 - (zSq / 2) - (xSq / 2) + (zSq * xSq / 3)),
                    cubePos.Z * double.Sqrt(1 - (xSq / 2) - (ySq / 2) + (xSq * ySq / 3))
                );

                var normal = MathEx.ToFloat(double3.NormalizeOrZero(spherePos));

                spherePos *= radius;
                spherePos -= nodeCenter;
                var floatPos = MathEx.ToFloat(spherePos);

                var lengthSq = spherePos.LengthSquared();
                if (lengthSq > maxOffset) maxOffset = lengthSq;

                vertices[u + v * VerticesPerSide] = new Vertex
                {
                    Position = floatPos,
                    Normal = normal,
                    Uv = new float2((float)uOffset, 1.0f - (float)vOffset)
                };
            }
        }

        if (_indices is null)
        {
            _indices = new uint[SquaresPerSide * SquaresPerSide * 6];
            
            int[] baseIndices = [0, 1, VerticesPerSide + 1, VerticesPerSide + 1, VerticesPerSide, 0];

            for (var v = 0; v < SquaresPerSide; v++)
            {
                for (var u = 0; u < SquaresPerSide; u++)
                {
                    for (var i = 0; i < 6; i++)
                    {
                        _indices[i + u * 6 + v * 6 * SquaresPerSide] =
                            (uint)(baseIndices[i] + u + v * VerticesPerSide);
                    }
                }
            }
        }

        maxOffset = double.Sqrt(maxOffset);
        return new Mesh(vertices, _indices);
    }

    public static double3 GetChunkPosition(Face face, uint level, uint x, uint y, double radius) // local position
    {
        var scale = 1.0 / double.Pow(2, level);
        var cubePos = Origins[(int)face] + 2 * (x + 0.5) * scale * UDirections[(int)face] + 2 * (y + 0.5) * scale * VDirections[(int)face];

        var xSq = cubePos.X * cubePos.X;
        var ySq = cubePos.Y * cubePos.Y;
        var zSq = cubePos.Z * cubePos.Z;
        
        var spherePos = new double3(
            cubePos.X * double.Sqrt(1 - (ySq / 2) - (zSq / 2) + (ySq * zSq / 3)),
            cubePos.Y * double.Sqrt(1 - (zSq / 2) - (xSq / 2) + (zSq * xSq / 3)),
            cubePos.Z * double.Sqrt(1 - (xSq / 2) - (ySq / 2) + (xSq * ySq / 3))
        );
        
        return spherePos * radius;
    }
}