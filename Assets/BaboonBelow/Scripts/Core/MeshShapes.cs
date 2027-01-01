using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Simple meshes built in code.</summary>
    public static class MeshShapes
    {
        static Mesh cube, quad, disc, ring, sphere, slashArcMesh;
        public static Mesh Cube
        {
            get
            {
                if (!cube)
                    cube = RoundBox(Vector3.one * .5f, .04f);
                return cube;
            }
        }

        public static Mesh Quad
        {
            get
            {
                if (!quad)
                {
                    quad = new Mesh { name = "quad" };
                    quad.vertices = new[]
                    {
                        new Vector3(-.5f, -.5f),
                        new Vector3(.5f, -.5f),
                        new Vector3(.5f, .5f),
                        new Vector3(-.5f, .5f)
                    };
                    quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                    quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                    quad.tangents = new[]
                    {
                        new Vector4(1, 0, 0, -1),
                        new Vector4(1, 0, 0, -1),
                        new Vector4(1, 0, 0, -1),
                        new Vector4(1, 0, 0, -1)
                    };
                    quad.colors32 = White(4);
                    quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                    quad.RecalculateBounds();
                }

                return quad;
            }
        }

        /// <summary>Flat square lying on the ground, facing up.</summary>
        public static Mesh Disc
        {
            get
            {
                if (!disc)
                {
                    disc = new Mesh { name = "disc" };
                    disc.vertices = new[]
                    {
                        new Vector3(-.5f, 0, -.5f),
                        new Vector3(.5f, 0, -.5f),
                        new Vector3(.5f, 0, .5f),
                        new Vector3(-.5f, 0, .5f)
                    };
                    disc.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                    disc.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                    disc.colors32 = White(4);
                    disc.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                    disc.RecalculateBounds();
                }

                return disc;
            }
        }

        static Color32[] White(int count)
        {
            var colors = new Color32[count];
            for (int i = 0; i < count; i++)
                colors[i] = new Color32(255, 255, 255, 255);
            return colors;
        }

        /// <summary>Ring wall used for shockwaves: radius 1, height 1, u goes around, v goes up.</summary>
        public static Mesh Ring
        {
            get
            {
                if (ring)
                    return ring;
                int count = 40;
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var colors = new List<Color32>();
                var triangles = new List<int>();
                for (int i = 0; i <= count; i++)
                {
                    float angle = i * Mathf.PI * 2 / count;
                    var delta = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    vertices.Add(delta);
                    vertices.Add(delta * 1.02f + Vector3.up);
                    uvs.Add(new Vector2(i * 8f / count, 0));
                    uvs.Add(new Vector2(i * 8f / count, 1));
                    colors.Add(new Color32(255, 255, 255, 255));
                    colors.Add(new Color32(255, 255, 255, 0));
                    if (i < count)
                    {
                        int k = i * 2;
                        triangles.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
                    }
                }

                ring = new Mesh { name = "ring" };
                ring.SetVertices(vertices);
                ring.SetUVs(0, uvs);
                ring.SetColors(colors);
                ring.SetTriangles(triangles, 0);
                ring.RecalculateNormals();
                ring.RecalculateBounds();
                return ring;
            }
        }

        public static Mesh Sphere
        {
            get
            {
                if (sphere)
                    return sphere;
                int a = 20;
                int b = 12;
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                for (int j = 0; j <= b; j++)
                {
                    for (int i = 0; i <= a; i++)
                    {
                        float th = j * Mathf.PI / b;
                        float ph = i * Mathf.PI * 2 / a;
                        vertices.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)));
                        uvs.Add(new Vector2(i * 4f / a, j * 2f / b));
                        if (i < a && j < b)
                        {
                            int k = j * (a + 1) + i;
                            triangles.AddRange(new[] { k, k + 1, k + a + 1, k + 1, k + a + 2, k + a + 1 });
                        }
                    }
                }

                sphere = new Mesh { name = "sphere" };
                sphere.SetVertices(vertices);
                sphere.SetNormals(vertices);
                sphere.SetUVs(0, uvs);
                var colors = new Color32[vertices.Count];
                for (int i = 0; i < colors.Length; i++)
                    colors[i] = new Color32(255, 255, 255, 255);
                sphere.colors32 = colors;
                var tan = new Vector4[vertices.Count];
                for (int i = 0; i < tan.Length; i++)
                    tan[i] = new Vector4(1, 0, 0, 1);
                sphere.tangents = tan;
                sphere.SetTriangles(triangles, 0);
                sphere.RecalculateBounds();
                return sphere;
            }
        }

        /// <summary>Crescent used for sword slashes and swing trails, lying in the xz plane, facing +z.</summary>
        public static Mesh SlashArc
        {
            get
            {
                if (slashArcMesh)
                    return slashArcMesh;
                int count = 14;
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var colors = new List<Color32>();
                var triangles = new List<int>();
                for (int i = 0; i <= count; i++)
                {
                    float forward = i / (float)count;
                    float angle = Mathf.Lerp(-70, 70, forward) * Mathf.Deg2Rad;
                    float width = Mathf.Sin(forward * Mathf.PI);
                    var delta = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    vertices.Add(delta);
                    vertices.Add(delta * (1 - .42f * width));
                    uvs.Add(new Vector2(forward, .5f));
                    uvs.Add(new Vector2(forward, 0));
                    byte q = (byte)(255 * width);
                    colors.Add(new Color32(255, 255, 255, q));
                    colors.Add(new Color32(255, 255, 255, 0));
                    if (i < count)
                    {
                        int k = i * 2;
                        triangles.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
                    }
                }

                slashArcMesh = new Mesh { name = "arc" };
                slashArcMesh.SetVertices(vertices);
                slashArcMesh.SetUVs(0, uvs);
                slashArcMesh.SetColors(colors);
                slashArcMesh.SetTriangles(triangles, 0);
                slashArcMesh.RecalculateNormals();
                slashArcMesh.RecalculateBounds();
                return slashArcMesh;
            }
        }

        /// <summary>Box with soft edges, half size h.</summary>
        public static Mesh RoundBox(Vector3 h, float radius, float uvs = 0)
        {
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .95f);
            var vertices = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tan = new List<Vector4>();
            var t = new List<int>();
            var ix = new[] { -1f, -.5f, .5f, 1f };
            foreach (var delta in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 start = Mathf.Abs(delta.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, delta);
                Vector3 end = Vector3.Cross(delta, start);
                int count = vertices.Count;
                for (int j = 0; j < 4; j++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float ha = Mathf.Abs(Vector3.Dot(start, h));
                        float hb = Mathf.Abs(Vector3.Dot(end, h));
                        float hd = Mathf.Abs(Vector3.Dot(delta, h));
                        bool ei = i == 0 || i == 3;
                        bool ej = j == 0 || j == 3;
                        float x = Mathf.Sign(ix[i]) * (ha - (ei ? 0 : radius));
                        float y = Mathf.Sign(ix[j]) * (hb - (ej ? 0 : radius));
                        float q = ei && ej ? .577f : ei || ej ? .7071f : 1;
                        var direction = (delta * q + start * (ei ? Mathf.Sign(ix[i]) * q : 0)
                            + end * (ej ? Mathf.Sign(ix[j]) * q : 0)).normalized;
                        var core = delta * (hd - radius) + start * Mathf.Sign(ix[i]) * (ha - radius)
                            + end * Mathf.Sign(ix[j]) * (hb - radius);
                        vertices.Add(core + direction * radius);
                        n.Add(direction);
                        uv.Add(uvs == 0 ? new Vector2(x / ha * .5f + .5f, y / hb * .5f + .5f) : uvs > 0 ? new Vector2(x, y) * uvs
                            : new Vector2(y, x) * -uvs);
                        tan.Add(new Vector4(start.x, start.y, start.z, 1));
                    }
                }

                for (int j = 0; j < 3; j++)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        int k = count + j * 4 + i;
                        t.AddRange(new[] { k, k + 1, k + 5, k, k + 5, k + 4 });
                    }
                }
            }

            var mesh = new Mesh { name = "roundbox" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTangents(tan);
            var colors = new Color32[vertices.Count];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = colors;
            mesh.SetTriangles(t, 0);
            // make sure faces point outwards
            var tr = mesh.triangles;
            if (Vector3.Dot(Vector3.Cross(vertices[tr[1]] - vertices[tr[0]], vertices[tr[2]] - vertices[tr[0]]), n[tr[0]]) < 0)
            {
                for (int i = 0; i < tr.Length; i += 3)
                    (tr[i + 1], tr[i + 2]) = (tr[i + 2], tr[i + 1]);
                mesh.triangles = tr;
            }

            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
