using System.Collections.Generic;
using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Merges many boxes / cylinders into a single Mesh so that a whole track chunk
    /// (ballast + 6 rails + 45 sleepers) costs ONE draw call instead of fifty.
    /// Winding rule: triangles are emitted as (0,1,2) and (0,2,3) with
    /// Cross(b - a, c - a) == outward normal, which is front facing in Unity.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class MeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>(1024);
        readonly List<Vector3> normals = new List<Vector3>(1024);
        readonly List<Vector2> uvs = new List<Vector2>(1024);
        readonly List<int> triangles = new List<int>(2048);

        static readonly Vector3 AxisX = new Vector3(1f, 0f, 0f);
        static readonly Vector3 AxisY = new Vector3(0f, 1f, 0f);
        static readonly Vector3 AxisZ = new Vector3(0f, 0f, 1f);

        public int VertexCount { get { return vertices.Count; } }

        public void AddBox(Vector3 center, Vector3 size)
        {
            AddBox(center, size, Quaternion.identity);
        }

        /// <summary>Adds an axis-aligned box, optionally rotated around its own centre.</summary>
        public void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;

            // +X : u = +Y, v = +Z
            AddFace(center, rotation, AxisX, AxisY, AxisZ, h.x, h.y, h.z);
            // -X : u = +Z, v = +Y
            AddFace(center, rotation, -AxisX, AxisZ, AxisY, h.x, h.z, h.y);
            // +Y : u = +Z, v = +X
            AddFace(center, rotation, AxisY, AxisZ, AxisX, h.y, h.z, h.x);
            // -Y : u = +X, v = +Z
            AddFace(center, rotation, -AxisY, AxisX, AxisZ, h.y, h.x, h.z);
            // +Z : u = +X, v = +Y
            AddFace(center, rotation, AxisZ, AxisX, AxisY, h.z, h.x, h.y);
            // -Z : u = +Y, v = +X
            AddFace(center, rotation, -AxisZ, AxisY, AxisX, h.z, h.y, h.x);
        }

        /// <summary>Four vertical faces only - used for buildings so the roof can take its own material.</summary>
        public void AddBoxWalls(Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            AddFace(center, Quaternion.identity, AxisX, AxisY, AxisZ, h.x, h.y, h.z);
            AddFace(center, Quaternion.identity, -AxisX, AxisZ, AxisY, h.x, h.z, h.y);
            AddFace(center, Quaternion.identity, AxisZ, AxisX, AxisY, h.z, h.x, h.y);
            AddFace(center, Quaternion.identity, -AxisZ, AxisY, AxisX, h.z, h.y, h.x);
        }

        /// <summary>Top face only, for roofs.</summary>
        public void AddBoxTop(Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            AddFace(center, Quaternion.identity, AxisY, AxisZ, AxisX, h.y, h.z, h.x);
        }

        void AddFace(Vector3 center, Quaternion rotation, Vector3 n, Vector3 u, Vector3 v,
                     float halfN, float halfU, float halfV)
        {
            Vector3 faceCenter = center + rotation * (n * halfN);
            Vector3 uFull = rotation * (u * (halfU * 2f));
            Vector3 vFull = rotation * (v * (halfV * 2f));

            Vector3 p0 = faceCenter - uFull * 0.5f - vFull * 0.5f;
            Vector3 p1 = p0 + uFull;
            Vector3 p2 = p0 + uFull + vFull;
            Vector3 p3 = p0 + vFull;

            float uScale = Mathf.Max(0.01f, halfU * 2f);
            float vScale = Mathf.Max(0.01f, halfV * 2f);

            AddQuad(p0, p1, p2, p3, rotation * n,
                    new Vector2(0f, 0f),
                    new Vector2(uScale, 0f),
                    new Vector2(uScale, vScale),
                    new Vector2(0f, vScale));
        }

        /// <summary>Adds a vertical cylinder standing on <paramref name="baseCenter"/>.</summary>
        public void AddCylinder(Vector3 baseCenter, float radius, float height, int segments = 8, bool capTop = true)
        {
            segments = Mathf.Max(3, segments);
            float step = Mathf.PI * 2f / segments;

            for (int i = 0; i < segments; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;

                Vector3 dir0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 dir1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                Vector3 bottom0 = baseCenter + dir0 * radius;
                Vector3 bottom1 = baseCenter + dir1 * radius;
                Vector3 top0 = bottom0 + Vector3.up * height;
                Vector3 top1 = bottom1 + Vector3.up * height;

                Vector3 normal = (dir0 + dir1).normalized;
                // Vertex order gives Cross(p1 - p0, p2 - p0) == outward normal.
                AddQuad(bottom0, top0, top1, bottom1, normal,
                        new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));

                if (capTop)
                {
                    AddTriangle(baseCenter + Vector3.up * height, top1, top0, Vector3.up);
                }
            }
        }

        /// <summary>Adds a cone (used for tree canopies and lamps).</summary>
        public void AddCone(Vector3 baseCenter, float radius, float height, int segments = 8)
        {
            segments = Mathf.Max(3, segments);
            float step = Mathf.PI * 2f / segments;
            Vector3 apex = baseCenter + Vector3.up * height;

            for (int i = 0; i < segments; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;

                Vector3 mid = (p0 + p1) * 0.5f - baseCenter;
                Vector3 normal = (mid.normalized * height + Vector3.up * radius).normalized;
                AddTriangle(p0, apex, p1, normal);
            }
        }

        public void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal,
                            Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3)
        {
            int start = vertices.Count;

            vertices.Add(p0); vertices.Add(p1); vertices.Add(p2); vertices.Add(p3);
            normals.Add(normal); normals.Add(normal); normals.Add(normal); normals.Add(normal);
            uvs.Add(uv0); uvs.Add(uv1); uvs.Add(uv2); uvs.Add(uv3);

            triangles.Add(start + 0); triangles.Add(start + 1); triangles.Add(start + 2);
            triangles.Add(start + 0); triangles.Add(start + 2); triangles.Add(start + 3);
        }

        public void AddTriangle(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 normal)
        {
            int start = vertices.Count;

            vertices.Add(p0); vertices.Add(p1); vertices.Add(p2);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));

            triangles.Add(start + 0); triangles.Add(start + 1); triangles.Add(start + 2);
        }

        public Mesh Build(string meshName)
        {
            Mesh mesh = new Mesh();
            mesh.name = meshName;
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
