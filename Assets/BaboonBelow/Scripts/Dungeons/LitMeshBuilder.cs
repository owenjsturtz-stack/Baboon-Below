using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Collects triangles, then paints torch light into every corner.</summary>
    public sealed class LitMeshBuilder
    {
        sealed class SourceMesh
        {
            public Vector3[] vertices, normals;
            public Vector4[] tangents;
            public Vector2[] uv;
            public int[] indices;
        }

        static readonly Dictionary<string, SourceMesh> sources = new Dictionary<string, SourceMesh>();
        public static void Forget() => sources.Clear();
        public readonly List<Vector3> vertices = new List<Vector3>(4096);
        public readonly List<Vector3> normals = new List<Vector3>(4096);
        public readonly List<Vector4> tangents = new List<Vector4>(4096);
        public readonly List<Vector2> uv = new List<Vector2>(4096);
        public readonly List<float> layers = new List<float>(4096);
        public readonly List<float> ao = new List<float>(4096);
        public readonly List<int> indices = new List<int>(8192);
        public int AddVertex(Vector3 point, Vector3 nn, Vector3 tan, Vector2 u, float length, float a)
        {
            vertices.Add(point);
            normals.Add(nn);
            tangents.Add(new Vector4(tan.x, tan.y, tan.z, 1));
            uv.Add(u);
            layers.Add(length);
            ao.Add(a);
            return vertices.Count - 1;
        }

        public void Quad(int a, int b, int c, int direction)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
            indices.Add(a);
            indices.Add(c);
            indices.Add(direction);
        }

        public void Add(string mesh, Vector3 point, Quaternion rotation, float s, float aoLow = .55f) => Add(mesh, point, rotation,
            Vector3.one * s, aoLow);
        public readonly List<(string mesh, Vector3 p, Quaternion r, Vector3 s)> placed = new List<(string, Vector3, Quaternion, Vector3)>();
        public void Add(string mesh, Vector3 point, Quaternion rotation, Vector3 start, float aoLow = .55f)
        {
            placed.Add((mesh, point, rotation, start));
            if (!sources.TryGetValue(mesh, out var sourceMesh))
            {
                var q = AssetLoader.Mesh(mesh);
                sources[mesh] = sourceMesh = new SourceMesh
                {
                    vertices = q.vertices,
                    normals = q.normals,
                    tangents = q.tangents,
                    uv = q.uv,
                    indices = q.triangles
                };
                if (sourceMesh.tangents.Length != sourceMesh.vertices.Length)
                {
                    sourceMesh.tangents = new Vector4[sourceMesh.vertices.Length];
                    for (int i = 0; i < sourceMesh.tangents.Length; i++)
                        sourceMesh.tangents[i] = new Vector4(1, 0, 0, 1);
                }
            }

            bool flip = start.x * start.y * start.z < 0;
            var sg = new Vector3(Mathf.Sign(start.x), Mathf.Sign(start.y), Mathf.Sign(start.z));
            int offset = vertices.Count;
            for (int i = 0; i < sourceMesh.vertices.Length; i++)
            {
                var other = point + rotation * Vector3.Scale(sourceMesh.vertices[i], start);
                vertices.Add(other);
                normals.Add(rotation * Vector3.Scale(sourceMesh.normals[i], sg));
                var tt = rotation * Vector3.Scale(sourceMesh.tangents[i], sg);
                tangents.Add(new Vector4(tt.x, tt.y, tt.z, flip ? -sourceMesh.tangents[i].w : sourceMesh.tangents[i].w));
                uv.Add(sourceMesh.uv[i]);
                layers.Add(0);
                ao.Add(Mathf.Lerp(aoLow, 1, Mathf.Clamp01(other.y / .7f)));
            }

            if (flip)
            {
                for (int i = 0; i < sourceMesh.indices.Length; i += 3)
                {
                    indices.Add(sourceMesh.indices[i] + offset);
                    indices.Add(sourceMesh.indices[i + 2] + offset);
                    indices.Add(sourceMesh.indices[i + 1] + offset);
                }
            }
            else
            {
                for (int i = 0; i < sourceMesh.indices.Length; i++)
                    indices.Add(sourceMesh.indices[i] + offset);
            }
        }

        public static Vector3 sunDir;
        public static Color sun = Color.black;
        static Color EncodeLight(Color color) => new Color(Mathf.Sqrt(Mathf.Clamp01(color.r * .25f)),
            Mathf.Sqrt(Mathf.Clamp01(color.g * .25f)), Mathf.Sqrt(Mathf.Clamp01(color.b * .25f)));
        /// <summary>Glowing cracks gather in patches with calm stone in between, and stay quiet overhead.</summary>
        static float Vein(Vector3 point, Vector3 normal)
        {
            float perlinNoise = Mathf.PerlinNoise(point.x * .27f + point.y * .19f + 131.3f, point.z * .27f - point.y * .13f + 77.7f);
            perlinNoise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .64f, perlinNoise));
            return Mathf.Lerp(.05f, 1.12f, perlinNoise) * (normal.y < -.5f ? .55f : 1);
        }

        public Mesh Bake(string name, Biome biome, List<LightSource> lights, List<Vector4> occ, Vector3 origin)
        {
            if (GameManager.testing)
            {
                int bad = 0;
                for (int i = 0; i < indices.Count; i += 3)
                {
                    var sideways = Vector3.Cross(vertices[indices[i + 1]] - vertices[indices[i]],
                        vertices[indices[i + 2]] - vertices[indices[i]]);
                    if (Vector3.Dot(sideways, normals[indices[i]] + normals[indices[i + 1]] + normals[indices[i + 2]]) < -1e-7f)
                        bad++;
                }

                if (bad > indices.Count / 50)
                    TestSettings.Log("INSIDE OUT " + name + " " + bad + " of " + indices.Count / 3 + " in " + biome.name);
            }

            bool veins = Application.isPlaying && (name == "walls" || name == "floor");
            int count = vertices.Count;
            var colors = new Color32[count];
            var ld = new List<Vector4>(count);
            int nl = lights.Count;
            for (int i = 0; i < count; i++)
            {
                var point = vertices[i];
                var normal = normals[i];
                float up = normal.y * .5f + .5f;
                float radius = Mathf.Lerp(biome.ground.r, biome.sky.r, up);
                float g = Mathf.Lerp(biome.ground.g, biome.sky.g, up);
                float b = Mathf.Lerp(biome.ground.b, biome.sky.b, up);
                float dx = 0;
                float dy = 0;
                float dz = 0;
                float tot = radius + g + b;
                if (sun.r > 0)
                {
                    float sd = Mathf.Max(0, normal.x * sunDir.x + normal.y * sunDir.y + normal.z * sunDir.z);
                    radius += sun.r * sd;
                    g += sun.g * sd;
                    b += sun.b * sd;
                    float width = (sun.r + sun.g + sun.b) * sd;
                    dx += sunDir.x * width;
                    dy += sunDir.y * width;
                    dz += sunDir.z * width;
                    tot += width;
                }

                for (int k = 0; k < nl; k++)
                {
                    var lightSource = lights[k];
                    float ex = lightSource.position.x - point.x;
                    float ey = lightSource.position.y - point.y;
                    float ez = lightSource.position.z - point.z;
                    float q = ex * ex + ey * ey + ez * ez;
                    if (q > lightSource.range * lightSource.range)
                        continue;
                    float distance = Mathf.Sqrt(q) + .001f;
                    float a = 1 - distance / lightSource.range;
                    a = a * a * 1.75f / (1 + q * .07f);
                    float nd = (ex * normal.x + ey * normal.y + ez * normal.z) / distance * .8f + .2f;
                    if (nd <= 0)
                        continue;
                    a *= nd;
                    if (distance > .9f)
                    {
                        for (int o = 0; o < occ.Count; o++)
                        {
                            var c = occ[o];
                            if (point.y > c.w && lightSource.position.y > c.w)
                                continue;
                            float ux = lightSource.position.x - point.x;
                            float uz = lightSource.position.z - point.z;
                            float m = ux * ux + uz * uz;
                            if (m < .01f)
                                continue;
                            float t = ((c.x - point.x) * ux + (c.y - point.z) * uz) / m;
                            if (t < .04f || t > .96f)
                                continue;
                            float hh = point.y + (lightSource.position.y - point.y) * t;
                            if (hh > c.w)
                                continue;
                            float sx = point.x + ux * t - c.x;
                            float sz = point.z + uz * t - c.y;
                            float s = Mathf.Sqrt(sx * sx + sz * sz) / c.z;
                            if (s < 1.25f)
                                a *= s < .75f ? .25f : .25f + .75f * (s - .75f) * 2;
                        }
                    }

                    radius += lightSource.color.r * a;
                    g += lightSource.color.g * a;
                    b += lightSource.color.b * a;
                    float width = (lightSource.color.r + lightSource.color.g + lightSource.color.b) * a;
                    dx += ex / distance * width;
                    dy += ey / distance * width;
                    dz += ez / distance * width;
                    tot += width;
                }

                float A = ao[i];
                var encodeLight = EncodeLight(new Color(radius * A, g * A, b * A));
                encodeLight.a = layers[i];
                colors[i] = encodeLight;
                ld.Add(new Vector4(dx / tot, dy / tot, dz / tot, veins ? Vein(point, normal) : 1));
                vertices[i] = point - origin;
            }

            var mesh = new Mesh { name = name };
            if (count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, ld);
            mesh.colors32 = colors;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(Application.isPlaying);
            return mesh;
        }

        public void Clear()
        {
            placed.Clear();
            vertices.Clear();
            normals.Clear();
            tangents.Clear();
            uv.Clear();
            layers.Clear();
            ao.Clear();
            indices.Clear();
        }
    }
}
