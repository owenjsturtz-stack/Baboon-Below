using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The castle between runs: a great hall with columns, a starry ceiling, coloured windows and glowing portals.</summary>
    public static partial class World
    {
        static readonly LitMeshBuilder hallMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder carpetMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder vaultMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder mk = new LitMeshBuilder();
        static readonly LitMeshBuilder mg = new LitMeshBuilder();
        static readonly LitMeshBuilder mi = new LitMeshBuilder();
        static readonly LitMeshBuilder md = new LitMeshBuilder();
        public static Material hallM, gearM, itemM, darkM, dark2M, vaultM, carpetM, plankM;
        public const float ColumnX = 5.2f;
        public const float HallWallX = 12;
        public const float HallBackZ = -10;
        public const float HallFrontZ = 14;
        public const float Arc = 5.28f;
        public const float HallWallTop = 10.4f;
        public const float Vh = 3.4f;
        public const float Half = .42f;
        public static readonly float[] columnZ = { -7, -2.2f, 2.6f, 7.4f, 12.2f };
        public static readonly float[] bayCenterZ = { -4.6f, .2f, 5.0f, 9.8f };
        public static readonly Color[] Glass =
        {
            new Color(1, .30f, .22f),
            new Color(.25f, .55f, 1),
            new Color(1, .75f, .22f),
            new Color(.35f, .95f, .55f),
            new Color(.80f, .40f, 1),
            new Color(1, .55f, .20f)
        };
        public static Material Tile(string first, Color glow, float lay = 0)
        {
            var material = new Material(AssetLoader.Shader("World"))
            {
                name = first
            };
            material.SetTexture(ShaderIds.Main, AssetLoader.Texture(first + "_a"));
            material.SetTexture(ShaderIds.Pack, AssetLoader.Texture(first + "_n"));
            material.SetTexture(ShaderIds.Lay, AssetLoader.Texture(biome.lay + "_a"));
            material.SetFloat(ShaderIds.LayAmt, lay);
            material.SetColor(ShaderIds.Glow, glow);
            return material;
        }

        static void HallMats()
        {
            hallM = Tile("Hall", new Color(1.55f, 1.45f, 1.35f));
            AssetLoader.Detail(hallM);
            hallM.SetFloat(ShaderIds.Facet, .6f);
            itemM = Tile("Items", new Color(1.5f, 1.4f, 1.3f));
            itemM.SetFloat(ShaderIds.Facet, 1);
            gearM = Tile("Gear", new Color(1.4f, 1.35f, 1.3f));
            gearM.SetFloat(ShaderIds.Facet, .7f);
            darkM = Tile("Items", Color.black, .30f);
            darkM.SetFloat(ShaderIds.Stone, 1);
            dark2M = Tile("Gear", Color.black, .30f);
            dark2M.SetFloat(ShaderIds.Stone, 1);
            vaultM = Tile("hall_vault", new Color(1.5f, 1.1f, .55f));
            carpetM = Tile("carpet", Color.white);
            plankM = Tile("wood", Color.white);
            plankM.SetColor(ShaderIds.Tint, new Color(.80f, .70f, .62f));
        }

        // ---------- building blocks
        /// <summary>A bent sheet given by a function of two numbers from 0 to 1. The second one runs upwards. Eye tells which side is seen.</summary>
        static void Surf(LitMeshBuilder mesh, int nu, int nv, Func<float, float, Vector3> f, Vector3 eye, float scale,
            Func<Vector3, float> ao, bool world = false, float lay = 0)
        {
            int width = nu + 1;
            int count = mesh.vertices.Count;
            int jm = nv / 2;
            int im = nu / 2;
            var q = new Vector3[width * (nv + 1)];
            for (int j = 0; j <= nv; j++)
            {
                for (int i = 0; i <= nu; i++)
                    q[j * width + i] = f(i / (float)nu, j / (float)nv);
            }

            var us = new float[width];
            var vs = new float[nv + 1];
            for (int i = 1; i <= nu; i++)
                us[i] = us[i - 1] + (q[jm * width + i] - q[jm * width + i - 1]).magnitude;
            for (int j = 1; j <= nv; j++)
                vs[j] = vs[j - 1] + (q[j * width + im] - q[(j - 1) * width + im]).magnitude;
            Vector3 Da(int i, int j) => q[j * width + Mathf.Min(i + 1, nu)] - q[j * width + Mathf.Max(i - 1, 0)];
            Vector3 Db(int i, int j) => q[Mathf.Min(j + 1, nv) * width + i] - q[Mathf.Max(j - 1, 0) * width + i];
            var sideways = Vector3.Cross(Da(im, jm), Db(im, jm));
            bool flip = Vector3.Dot(sideways, eye - q[jm * width + im]) < 0;
            var nm = sideways.normalized * (flip ? -1 : 1);
            var tm = Vector3.Cross(Db(im, jm), nm);
            float sg = Vector3.Dot(tm, Da(im, jm)) >= 0 ? 1 : -1;
            var ax = Mathf.Abs(nm.x) > Mathf.Abs(nm.z) && Mathf.Abs(nm.x) > Mathf.Abs(nm.y) ? Vector3.forward : Vector3.right;
            bool lying = Mathf.Abs(nm.y) > .8f;
            if (world)
                sg = Vector3.Dot(tm, ax) >= 0 ? 1 : -1;
            for (int j = 0; j <= nv; j++)
            {
                for (int i = 0; i <= nu; i++)
                {
                    var point = q[j * width + i];
                    var db = Db(i, j);
                    var normal = Vector3.Cross(Da(i, j), db).normalized * (flip ? -1 : 1);
                    if (normal == Vector3.zero)
                        normal = nm;
                    var target = Vector3.Cross(db.normalized, normal).normalized;
                    var uv = world ? new Vector2(sg * Vector3.Dot(point, ax), lying ? point.z : point.y) : new Vector2(sg * us[i], vs[j]);
                    mesh.AddVertex(point, normal, target, uv / scale, lay, ao(point));
                }
            }

            for (int j = 0; j < nv; j++)
            {
                for (int i = 0; i < nu; i++)
                {
                    int k = count + j * width + i;
                    if (flip)
                        mesh.Quad(k, k + width, k + width + 1, k + 1);
                    else
                        mesh.Quad(k, k + 1, k + width + 1, k + width);
                }
            }
        }

        static int SegmentCount(float length, float s = .9f) => Mathf.Clamp(Mathf.RoundToInt(length / s), 1, 40);
        static void Rect(LitMeshBuilder mesh, Vector3 offset, Vector3 u, Vector3 vector, Vector3 eye, float scale, Func<Vector3, float> ao,
            float seg = .9f, float lay = 0) => Surf(mesh, SegmentCount(u.magnitude, seg), SegmentCount(vector.magnitude, seg),
            (a, b) => offset + u * a + vector * b, eye, scale, ao, true, lay);
        /// <summary>A straight stone or beam.</summary>
        static void AddBeam(LitMeshBuilder mesh, Vector3 center, Vector3 h, float scale, Func<Vector3, float> ao, bool bottom = true,
            bool top = true)
        {
            Vector3 X = new Vector3(h.x, 0, 0);
            Vector3 Y = new Vector3(0, h.y, 0);
            Vector3 Z = new Vector3(0, 0, h.z);
            for (int s = -1; s <= 1; s += 2)
            {
                Rect(mesh, center + X * s - Z - Y, Z * 2, Y * 2, center + Vector3.right * (s * 99), scale, ao);
                Rect(mesh, center + Z * s - X - Y, X * 2, Y * 2, center + Vector3.forward * (s * 99), scale, ao);
                if (s > 0 ? top : bottom)
                    Rect(mesh, center + Y * s - X - Z, X * 2, Z * 2, center + Vector3.up * (s * 99), scale, ao);
            }
        }

        /// <summary>A rib that follows a line on a curved ceiling.</summary>
        static void AddRib(LitMeshBuilder mesh, int count, Func<float, Vector3> f, Func<Vector3, Vector3> inward, float width,
            float distance, float scale, Func<Vector3, float> ao)
        {
            Vector3 S(float a)
            {
                var target = f(Mathf.Min(1, a + .02f)) - f(Mathf.Max(0, a - .02f));
                return Vector3.Cross(target, inward(f(a))).normalized;
            }

            var mid = f(.5f);
            var mi_ = inward(mid);
            var ms = S(.5f);
            Surf(mesh, count, 1, (a, b) =>
            {
                var point = f(a);
                return point + inward(point) * distance + S(a) * (width * (b - .5f));
            }, mid + mi_ * 50, scale, ao);
            for (int s = -1; s <= 1; s += 2)
            {
                int k = s;
                Surf(mesh, count, 1, (a, b) =>
                {
                    var point = f(a);
                    return point + S(a) * (width * .5f * k) + inward(point) * (distance * b);
                }, mid + ms * (50 * k), scale, ao);
            }
        }

        static readonly List<Vector4> hallOcc = new List<Vector4>();
        static float FloorShade(Vector3 point)
        {
            float distance = Mathf.Min(HallWallX - Mathf.Abs(point.x), Mathf.Min(point.z - HallBackZ, HallFrontZ - point.z));
            float a = Mathf.Lerp(.50f, 1, Mathf.Clamp01(distance / 1.5f));
            foreach (float z in columnZ)
            {
                float length = new Vector2(Mathf.Abs(point.x) - ColumnX, point.z - z).magnitude;
                a *= Mathf.Lerp(.55f, 1, Mathf.Clamp01((length - .5f) / .9f));
            }

            return a;
        }

        static float WallShade(Vector3 point) => Mathf.Lerp(.55f, 1, Mathf.Clamp01(point.y / 1.3f)) * Mathf.Lerp(1, .72f,
            Mathf.Clamp01((point.y - 8) / 6));
        static float SkyShade(Vector3 point) => Mathf.Lerp(1, .80f, Mathf.Clamp01((point.y - HallWallTop - 2) / 3));
        static float EvenShade(Vector3 point) => .78f;
        static void Region(Transform target, string name, List<LightSource> lights)
        {
            Skin(target, wallMesh, Vector3.zero, 4.2f);
            AddMeshObject(target, name + " stone", wallMesh, wallM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " hall", hallMesh, hallM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " props", propMesh, propM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " ruins", ruinMesh, ruinM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " camp", campMesh, campM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " wood", mk, plankM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " items", mi, itemM, lights, noOcc, Vector3.zero);
            AddMeshObject(target, name + " gear", mg, gearM, lights, noOcc, Vector3.zero);
        }

        /// <summary>Extra things baked with the light of the place, for example the weapons on the wall.</summary>
        public static GameObject Show(Transform target, string name, Material material,
            IEnumerable<(string mesh, Vector3 p, Quaternion r, Vector3 s)> list)
        {
            md.Clear();
            foreach (var q in list)
                md.Add(q.mesh, q.p, q.r, q.s, 1);
            if (md.vertices.Count == 0)
                return null;
            var created = Helpers.NewObject(name, target, md.Bake(name, biome, Atmosphere.lights, noOcc, Vector3.zero), material);
            md.Clear();
            return created;
        }

        /// <summary>A small picture of the room, seen from its middle, that shiny floors mirror.</summary>
        public static Cubemap Mirror(Vector3 center, Vector3 h, List<LightSource> lights, int count,
            List<(Vector3 p, Vector3 half, Color c)> panes = null)
        {
            var cube = new Cubemap(count, TextureFormat.RGBAHalf, true)
            {
                name = "mirror",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            var colors = new Color[count * count];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < count; y++)
                {
                    for (int x = 0; x < count; x++)
                    {
                        float u = (x + .5f) / count * 2 - 1;
                        float v = (y + .5f) / count * 2 - 1;
                        var delta = f switch
                        {
                            0 => new Vector3(1, -v, -u),
                            1 => new Vector3(-1, -v, u),
                            2 => new Vector3(u, 1, v),
                            3 => new Vector3(u, -1, -v),
                            4 => new Vector3(u, -v, 1),
                            _ => new Vector3(-u, -v, -1)};
                        float kx = h.x / Mathf.Max(1e-4f, Mathf.Abs(delta.x));
                        float ky = (delta.y > 0 ? 2 * h.y - center.y : center.y) / Mathf.Max(1e-4f, Mathf.Abs(delta.y));
                        float kz = h.z / Mathf.Max(1e-4f, Mathf.Abs(delta.z));
                        float k = Mathf.Min(kx, Mathf.Min(ky, kz));
                        var nn = k == kx ? new Vector3(-Mathf.Sign(delta.x), 0, 0) : k == ky ? new Vector3(0, -Mathf.Sign(delta.y), 0)
                            : new Vector3(0, 0, -Mathf.Sign(delta.z));
                        var point = center + delta * k;
                        var direction = delta.normalized;
                        float up = nn.y * .5f + .5f;
                        var tint = Color.Lerp(biome.ground, biome.sky, up);
                        var glow = Color.black;
                        for (int i = 0; i < lights.Count; i++)
                        {
                            var lightSource = lights[i];
                            var other = lightSource.position - point;
                            float squaredLength = other.sqrMagnitude;
                            if (squaredLength < lightSource.range * lightSource.range)
                            {
                                float radius = Mathf.Sqrt(squaredLength) + .001f;
                                float a = 1 - radius / lightSource.range;
                                a = a * a * 1.75f / (1 + squaredLength * .07f) * Mathf.Max(0, Vector3.Dot(other, nn) / radius * .8f + .2f);
                                tint += lightSource.color * a;
                            }

                            var offset = lightSource.position - center;
                            float od = offset.magnitude + .01f;
                            float alignment = Vector3.Dot(offset / od, direction);
                            float clamp = Mathf.Clamp(.34f / od, .035f, .30f);
                            float an = Mathf.Sqrt(Mathf.Max(0, 2 - 2 * alignment)) / clamp;
                            if (an < 3)
                                glow += lightSource.color * (3.4f * Mathf.Exp(-an * an * 1.3f));
                        }

                        tint *= .42f;
                        if (panes != null)
                        {
                            foreach (var pane in panes)
                            {
                                var other = point - pane.p;
                                if (Mathf.Abs(other.x) < pane.half.x && Mathf.Abs(other.y) < pane.half.y
                                    && Mathf.Abs(other.z) < pane.half.z)
                                    tint += pane.c;
                            }
                        }

                        colors[y * count + x] = new Color(tint.r + glow.r, tint.g + glow.g, tint.b + glow.b, 1);
                    }
                }

                cube.SetPixels(colors, (CubemapFace)f);
            }

            cube.Apply(true, Application.isPlaying);
            return cube;
        }

        // ---------- beams of light through the windows
        static readonly List<Vector3> sv = new List<Vector3>();
        static readonly List<Color> sc = new List<Color>();
        static readonly List<int> si = new List<int>();
        static readonly List<Vector2> su = new List<Vector2>();
        static readonly List<Vector3> pv = new List<Vector3>();
        static readonly List<Color> pc = new List<Color>();
        static readonly List<int> pi = new List<int>();
        static readonly List<Vector2> pu = new List<Vector2>();
        public static readonly List<(Vector3 a, Vector3 b)> beams = new List<(Vector3, Vector3)>();
    }
}
