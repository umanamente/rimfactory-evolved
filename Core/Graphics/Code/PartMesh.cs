using UnityEngine;

namespace ProjectRimFactory.Common;

internal static class PartMesh
{
    // The shader expands each quad using its layer index in the height channel.
    internal static Mesh Layers(string name, int count, float extent)
    {
        var vertices = new Vector3[4 * count];
        var triangles = new int[6 * count];
        for (int i = 0; i < count; ++i)
        {
            int v = i * 4, t = i * 6;
            vertices[v] = new(-.5f, i, -.5f);
            vertices[v + 1] = new(-.5f, i, .5f);
            vertices[v + 2] = new(.5f, i, .5f);
            vertices[v + 3] = new(.5f, i, -.5f);
            triangles[t] = triangles[t + 3] = v;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }
        return new Mesh
        {
            name = name, vertices = vertices, triangles = triangles,
            bounds = new Bounds(Vector3.zero, new Vector3(extent, 1, extent))
        };
    }
}
