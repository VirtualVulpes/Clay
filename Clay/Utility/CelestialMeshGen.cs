using Armature.Core;
using Armature.Rendering;
using Armature.Rendering.Meshes;
using Brutal.Numerics;
using Clay.Celestial;

namespace Clay.Utility;

public static class CelestialMeshGen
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

    private static readonly uint[] Indices = GetIndices();

    public static Mesh CreateChunkMesh(Face face, uint level, uint x, uint y, double radius, out double maxOffset)
    {
        var scale = 1.0 / double.Pow(2, level);

        const int skirtVertexCount = VerticesPerSide * 4;
        var vertices = new Vertex[VerticesPerSide * VerticesPerSide + skirtVertexCount];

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

                var spherePos = GetSpherePos(cubePos);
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

        // skirt vertices
        var depth = 0.05 * 2 * radius * scale;
        for (var e = 0; e < 4; e++)
        {
            var startIndex = 0;
            var indexOffset = 0;

            switch (e)
            {
                case 0:
                    startIndex = 0;
                    indexOffset = 1;
                    break;
                case 1:
                    startIndex = VerticesPerSide - 1;
                    indexOffset = VerticesPerSide;
                    break;
                case 2:
                    startIndex = VerticesPerSide * VerticesPerSide - 1;
                    indexOffset = -1;
                    break;
                case 3:
                    startIndex = VerticesPerSide * (VerticesPerSide - 1);
                    indexOffset = -VerticesPerSide;
                    break;
            }

            for (var i = 0; i < VerticesPerSide; i++)
            {
                var vertex = vertices[startIndex + indexOffset * i];

                var localPos = MathEx.ToDouble(vertex.Position) + nodeCenter;
                localPos -= depth * double3.NormalizeOrZero(localPos);

                vertices[i + VerticesPerSide * VerticesPerSide + e * VerticesPerSide] =
                    vertex with
                    {
                        Position = MathEx.ToFloat(localPos - nodeCenter)
                    };
            }
        }

        maxOffset = double.Sqrt(maxOffset);
        return new Mesh(vertices, Indices);
    }

    public static double3 GetChunkPosition(Face face, uint level, uint x, uint y, double radius) // local position
    {
        var scale = 1.0 / double.Pow(2, level);
        var cubePos = Origins[(int)face] + 2 * (x + 0.5) * scale * UDirections[(int)face] +
                      2 * (y + 0.5) * scale * VDirections[(int)face];

        return GetSpherePos(cubePos) * radius;
    }

    private static double3 GetSpherePos(double3 cubePos)
    {
        var xSq = cubePos.X * cubePos.X;
        var ySq = cubePos.Y * cubePos.Y;
        var zSq = cubePos.Z * cubePos.Z;

        var spherePos = new double3(
            cubePos.X * double.Sqrt(1 - (ySq / 2) - (zSq / 2) + (ySq * zSq / 3)),
            cubePos.Y * double.Sqrt(1 - (zSq / 2) - (xSq / 2) + (zSq * xSq / 3)),
            cubePos.Z * double.Sqrt(1 - (xSq / 2) - (ySq / 2) + (xSq * ySq / 3))
        );

        return spherePos;
    }

    private static uint[] GetIndices()
    {
        const int skirtIndexCount = SquaresPerSide * 6 * 4;
        var indices = new uint[SquaresPerSide * SquaresPerSide * 6 + skirtIndexCount];

        int[] baseIndices = [0, 1, VerticesPerSide + 1, VerticesPerSide + 1, VerticesPerSide, 0];

        for (var v = 0; v < SquaresPerSide; v++)
        {
            for (var u = 0; u < SquaresPerSide; u++)
            {
                for (var i = 0; i < 6; i++)
                {
                    indices[i + u * 6 + v * 6 * SquaresPerSide] =
                        (uint)(baseIndices[i] + u + v * VerticesPerSide);
                }
            }
        }

        // skirt indices
        for (var e = 0; e < 4; e++)
        {
            var index = 0;
            var indexOffset = 0;

            switch (e)
            {
                case 0:
                    index = 1;
                    indexOffset = -1;
                    break;
                case 1:
                    index = VerticesPerSide * 2 - 1;
                    indexOffset = -VerticesPerSide;
                    break;
                case 2:
                    index = VerticesPerSide * VerticesPerSide - 2;
                    indexOffset = 1;
                    break;
                case 3:
                    index = VerticesPerSide * (VerticesPerSide - 2);
                    indexOffset = VerticesPerSide;
                    break;
            }

            for (var u = 0; u < SquaresPerSide; u++)
            {
                var start = VerticesPerSide * VerticesPerSide + VerticesPerSide * e;
                int[] seamIndices =
                [
                    start + u, start + 1 + u, index + u * -indexOffset, index + u * -indexOffset,
                    index + u * -indexOffset + indexOffset, start + u
                ];

                for (var i = 0; i < 6; i++)
                {
                    indices[i + u * 6 + SquaresPerSide * SquaresPerSide * 6 + SquaresPerSide * 6 * e] =
                        (uint)seamIndices[i];
                }
            }
        }

        return indices;
    }
}