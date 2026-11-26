using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectMountain
{
    internal sealed class SurfaceNets
    {
        private static readonly Vector3Int[] Axes = { Vector3Int.right, Vector3Int.up, new(0, 0, 1) };
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Color32> colors = new();
        private readonly List<int> indices = new();

        // Reused for every chunk. The halo makes neighboring chunks compute the same dual vertex.
        private readonly int stride, slice;
        private readonly float[] density;
        private readonly Vector3[] net;

        public SurfaceNets(int width)
        {
            stride = width + 4;
            slice = stride * stride;
            density = new float[slice * stride];
            net = new Vector3[density.Length];
        }

        public void Build(MountainField field, Vector3Int chunk, Mesh target, List<GroundKind> kinds)
        {
            vertices.Clear();
            normals.Clear();
            colors.Clear();
            indices.Clear();
            kinds.Clear();
            target.Clear();

            int width = field.ChunkCells * MountainField.SamplesPerCell;
            Vector3Int start = chunk * width;
            Vector3Int min = Vector3Int.Max(start, Vector3Int.zero);
            if (chunk.x == 0) min.x = -1;
            if (chunk.y == 0) min.y = -1;
            if (chunk.z == 0) min.z = -1;
            Vector3Int max = Vector3Int.Min(start + Vector3Int.one * (width - 1), field.Size * MountainField.SamplesPerCell - Vector3Int.one);
            Vector3Int halo = min - Vector3Int.one;
            Vector3Int counts = max - halo + Vector3Int.one * 2;

            for (int z = 0; z < counts.z; z++)
            for (int y = 0; y < counts.y; y++)
            for (int x = 0; x < counts.x; x++)
                density[Index(x, y, z)] = field.DensityAt(halo + new Vector3Int(x, y, z));

            for (int z = 0; z < counts.z - 1; z++)
            for (int y = 0; y < counts.y - 1; y++)
            for (int x = 0; x < counts.x - 1; x++)
            {
                int index = Index(x, y, z);
                if (TryVertex(index, out Vector3 vertex))
                    net[index] = field.SamplePosition(halo + new Vector3Int(x, y, z)) + vertex * MountainField.SampleSpacing;
            }

            for (int z = 1; z < counts.z - 1; z++)
            for (int y = 1; y < counts.y - 1; y++)
            for (int x = 1; x < counts.x - 1; x++)
            {
                int index = Index(x, y, z);
                bool solid = density[index] > 0;
                Vector3Int point = halo + new Vector3Int(x, y, z);
                for (int axis = 0; axis < 3; axis++)
                {
                    if ((density[index + AxisStride(axis)] > 0) == solid) continue;
                    int u = AxisStride((axis + 1) % 3);
                    int v = AxisStride((axis + 2) % 3);
                    Vector3 a = net[index];
                    Vector3 b = net[index - u];
                    Vector3 c = net[index - u - v];
                    Vector3 d = net[index - v];
                    var material = field.SampleKind(solid ? point : point + Axes[axis]);
                    Color32 color = field.SurfaceColor(material, (a + b + c + d) * .25f);
                    if (!solid) (b, d) = (d, b);
                    if (AddTriangle(a, b, c, color)) kinds.Add(material);
                    if (AddTriangle(a, c, d, color)) kinds.Add(material);
                }
            }

            if (vertices.Count == 0) return;
            target.indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            target.SetVertices(vertices);
            target.SetNormals(normals);
            target.SetColors(colors);
            target.SetTriangles(indices, 0);
        }

        private bool TryVertex(int index, out Vector3 vertex)
        {
            vertex = Vector3.zero;
            bool first = density[index] > 0;
            int mask = 0;
            for (int corner = 1; corner < 8; corner++)
                if ((density[index + CornerStride(corner)] > 0) != first) mask |= 1 << corner;
            if (mask == 0) return false;

            int crossings = 0;
            for (int axis = 0; axis < 3; axis++)
            {
                int bit = 1 << axis;
                for (int corner = 0; corner < 8; corner++)
                {
                    if ((corner & bit) != 0 || (((mask >> corner) ^ (mask >> (corner | bit))) & 1) == 0) continue;
                    float d = density[index + CornerStride(corner)];
                    float next = density[index + CornerStride(corner | bit)];
                    vertex += new Vector3(corner & 1, (corner >> 1) & 1, (corner >> 2) & 1)
                        + (Vector3)Axes[axis] * (d / (d - next));
                    crossings++;
                }
            }
            vertex /= crossings;
            return true;
        }

        private bool AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            Vector3 cross = Vector3.Cross(b - a, c - a);
            if (cross.sqrMagnitude < 1e-12f) return false;
            Vector3 normal = cross.normalized;
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            return true;
        }

        private int AxisStride(int axis) => axis == 0 ? 1 : axis == 1 ? stride : slice;
        private int CornerStride(int i) => (i & 1) + ((i >> 1) & 1) * stride + ((i >> 2) & 1) * slice;
        private int Index(int x, int y, int z) => x + stride * y + slice * z;
    }
}
