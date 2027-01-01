using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The sides of the castle hall: portals, shop, ivy and light beams.</summary>
    public static partial class World
    {
        /// <summary>Turns a floor material into a shiny one. Wet = how many puddles.</summary>
        public static Material Shiny(Material material, Vector3 center, Vector3 h, Cubemap cube, float amount, float wet)
        {
            material.EnableKeyword("_ENV");
            material.SetTexture(ShaderIds.Env, cube);
            material.SetTexture(ShaderIds.Wet, AssetLoader.Texture("fx_noise"));
            material.SetVector(ShaderIds.EnvC, new Vector4(center.x, center.y, center.z, amount));
            material.SetVector(ShaderIds.EnvH, new Vector4(h.x, h.y, h.z, wet));
            return material;
        }

        static void Sheet(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, Color color, float alpha)
        {
            const int N = 6;
            const int M = 7;
            int count = sv.Count;
            for (int j = 0; j <= M; j++)
            {
                for (int i = 0; i <= N; i++)
                {
                    float u = i / (float)N;
                    float v = j / (float)M;
                    sv.Add(Vector3.Lerp(Vector3.Lerp(a0, a1, u), Vector3.Lerp(b0, b1, u), v));
                    float width = Mathf.Sin(u * Mathf.PI);
                    color.a = alpha * width * width * Mathf.Lerp(1, .10f, Mathf.Pow(v, .8f)) * Mathf.Clamp01(v * 9 + .15f);
                    sc.Add(color);
                    su.Add(new Vector2(.5f, .5f));
                }
            }

            for (int j = 0; j < M; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    int k = count + j * (N + 1) + i;
                    si.AddRange(new[] { k, k + 1, k + N + 2, k, k + N + 2, k + N + 1 });
                }
            }
        }

        /// <summary>A sunbeam from a window down to the floor, with the colours of the glass lying on the floor.</summary>
        static void Beam(List<LightSource> lights, Vector3 w, float hw, float hh, Vector3 direction, Color color)
        {
            Vector3 F(Vector3 point) => point + direction * ((point.y - .02f) / -direction.y);
            Vector3 up = Vector3.up * hh;
            Vector3 si_ = Vector3.forward * hw;
            for (int k = -1; k <= 1; k += 2)
            {
                var offset = si_ * (.42f * k);
                Sheet(w + offset - up, w + offset + up, F(w + offset - up), F(w + offset + up), color, .085f);
            }

            Sheet(w - si_, w + si_, F(w - si_), F(w + si_), color, .10f);
            for (int r = 0; r < 7; r++)
            {
                for (int q = 0; q < 3; q++)
                {
                    var start = w + si_ * ((q - 1) * .66f) + up * ((r - 3) / 3.4f);
                    var middle = F(start);
                    var dx_ = F(start + up * .16f) - middle;
                    var dz_ = Vector3.forward * (hw * .36f);
                    int count = pv.Count;
                    pv.Add(middle - dx_ * 1.35f - dz_ * 1.25f);
                    pv.Add(middle + dx_ * 1.35f - dz_ * 1.25f);
                    pv.Add(middle + dx_ * 1.35f + dz_ * 1.25f);
                    pv.Add(middle - dx_ * 1.35f + dz_ * 1.25f);
                    pu.Add(Vector2.zero);
                    pu.Add(Vector2.right);
                    pu.Add(Vector2.one);
                    pu.Add(Vector2.up);
                    var g = Glass[(r * 2 + q * 3 + r / 3) % 6];
                    g.a = .62f;
                    for (int i = 0; i < 4; i++)
                        pc.Add(g);
                    pi.AddRange(new[] { count, count + 3, count + 2, count, count + 2, count + 1 });
                }
            }

            var fl = F(w);
            lights.Add(new LightSource(fl + Vector3.up * .9f, color * .62f, 4.6f));
            beams.Add((w, fl));
        }

        static void Sheets(Transform target)
        {
            Mesh M(string label, List<Vector3> vertices, List<Vector2> uvs, List<Color> colors, List<int> i)
            {
                var mesh = new Mesh { name = label };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colors);
                mesh.SetTriangles(i, 0);
                mesh.RecalculateBounds();
                vertices.Clear();
                uvs.Clear();
                colors.Clear();
                i.Clear();
                return mesh;
            }

            if (sv.Count > 0)
                Helpers.NewObject("light beams", target, M("beams", sv, su, sc, si), AssetLoader.EffectMaterial("", true));
            if (pv.Count > 0)
                Helpers.NewObject("glass light", target, M("pools", pv, pu, pc, pi), AssetLoader.EffectMaterial("fx_glow", true));
        }

        public static Transform Swirl(Transform target, Vector3 point, float yaw, float width, float height, Color color, Color core,
            bool round, float amt = 1)
        {
            var material = AssetLoader.Make("Portal", "portal" + color + round + amt);
            material.SetTexture(ShaderIds.Noise, AssetLoader.Texture("fx_noise"));
            material.SetColor(ShaderIds.Color, color);
            material.SetColor(ShaderIds.Core, core);
            material.SetFloat(ShaderIds.Amt, amt);
            material.SetFloat(ShaderIds.Round, round ? 1 : 0);
            var group = Helpers.NewObject("swirl", target, MeshShapes.Quad, material).transform;
            group.localPosition = point;
            group.localRotation = Quaternion.Euler(0, yaw + 180, 0);
            group.localScale = new Vector3(width, height, 1);
            return group;
        }

        /// <summary>Where each world's portal stands in the hall.</summary>
        public static Vector3 PortalAt(int i) => new Vector3(-10.75f, 0, bayCenterZ[3 - i]);
        static void PortalSide(Transform target, List<LightSource> lights, Action<Vector3, Vector3, float, string> solid)
        {
            for (int i = 0; i < 3; i++)
            {
                var point = PortalAt(i);
                hallMesh.Add("portal", point, Quaternion.Euler(0, 90, 0), 1.12f);
                solid(point + new Vector3(0, .17f, 0), new Vector3(1.35f, .34f, 3.7f), 0, "step");
                foreach (int s in new[] { -1, 1 })
                {
                    solid(point + new Vector3(0, 1.9f, s * 1.62f), new Vector3(.75f, 3.8f, .75f), 0, "portal");
                }

                solid(point + new Vector3(-.75f, 2, 0), new Vector3(.5f, 4.4f, 4), 0, "wall");
                solid(point + new Vector3(0, 3.95f, 0), new Vector3(.8f, .9f, 2.6f), 0, "portal");
            }

            // the lounge: a warm fire, a table and benches
            var center = new Vector3(-9.2f, 0, bayCenterZ[0]);
            hallMesh.Add("table", center, Quaternion.identity, 1);
            foreach (int s in new[] { -1, 1 })
            {
                hallMesh.Add("bench", center + new Vector3(0, 0, s * .95f), Quaternion.identity, 1);
                solid(center + new Vector3(0, .17f, s * .95f), new Vector3(1.9f, .36f, .36f), 0, "bench");
            }

            solid(center + Vector3.up * .33f, new Vector3(2.1f, .66f, .92f), 0, "table");
            foreach (var(x, z, message, s)in new[]
            {
                (-.55f, .12f, "i_banana", 1.2f),
                (.45f, -.15f, "i_banana", 1.1f),
                (.75f, .20f, "i_heart", .8f)
            })
                mi.Add(message, center + new Vector3(x, .66f, z), Quaternion.Euler(0, x * 200, 0), s, 1);
            mg.Add("r_cup", center + new Vector3(.20f, .655f, .24f), Quaternion.identity, .7f, 1);
            mg.Add("r_cup", center + new Vector3(-.20f, .655f, -.25f), Quaternion.Euler(0, 40, 0), .7f, 1);
            hallMesh.Add("window", new Vector3(-HallWallX + .02f, 2.75f, bayCenterZ[0]), Quaternion.Euler(0, 90, 0), .92f, 1);
            hallMesh.Add("bookcase", new Vector3(-11.75f, 0, -6.45f), Quaternion.Euler(0, 90, 0), 1);
            hallMesh.Add("bookcase", new Vector3(-11.75f, 0, -2.85f), Quaternion.Euler(0, 90, 0), 1);
            solid(new Vector3(-11.75f, 1.05f, -6.45f), new Vector3(.5f, 2.2f, 1.4f), 0, "books");
            solid(new Vector3(-11.75f, 1.05f, -2.85f), new Vector3(.5f, 2.2f, 1.4f), 0, "books");
            hallMesh.Add("crossed", new Vector3(-HallWallX + .325f, 4.2f, 2.6f), Quaternion.Euler(0, 90, 0), 1.1f, 1);
            hallMesh.Add("crossed", new Vector3(-HallWallX + .325f, 4.2f, 7.4f), Quaternion.Euler(0, 90, 0), 1.1f, 1);
            foreach (float z in new[] { 2.6f, 7.4f, 12.2f })
            {
                var point = new Vector3(-11.45f, 0, z);
                propMesh.Add("brazier", point, Quaternion.Euler(0, z * 40, 0), .95f);
                flames.Add((point + Vector3.up * .82f, .20f, 0, biome.torch));
                solid(point + Vector3.up * .4f, new Vector3(.45f, .8f, .45f), 0, "brazier");
            }

            // the climbing corner
            var c0 = new Vector3(-10.75f, 0, -8.75f);
            foreach (var(other, _)in new[]
            {
                (new Vector3(0, 0, 0), 0),
                (new Vector3(0, 1.2f, 0), 0),
                (new Vector3(0, 2.4f, 0), 0),
                (new Vector3(2, 0, 0), 0)
            })
            {
                Block(c0 + other, true);
                solid(c0 + other + Vector3.up * .6f, new Vector3(1.98f, 1.2f, 1.98f), 0, "block");
            }

            AddIvy(target, c0 + new Vector3(.10f, .85f, .98f), 0, 1.0f, .92f);
            AddIvy(target, c0 + new Vector3(1.0f, 1.25f, 0), 90, 1.0f, .80f);
            propMesh.Add("shroom_big", new Vector3(-7.3f, 0, -8.9f), Quaternion.Euler(0, 30, 0), 1.3f);
            solid(new Vector3(-7.3f, .25f, -8.9f), new Vector3(.3f, .5f, .3f), 0, "stem");
        }

        /// <summary>A net of ivy that can be climbed.</summary>
        public static void AddIvy(Transform target, Vector3 point, float yaw, float sx, float sy, LitMeshBuilder mesh = null)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            (mesh ?? hallMesh).Add("ivy", point, q, new Vector3(sx, sy, 1), 1);
            var created = new GameObject("ivy") { layer = GameConstants.Climb };
            created.transform.SetParent(target, false);
            created.transform.position = point + q * new Vector3(0, 1.5f * sy, .07f);
            created.transform.rotation = q;
            var box = created.AddComponent<BoxCollider>();
            box.size = new Vector3(1.75f * sx, 3.0f * sy, .09f);
        }

        static void ShopSide(Transform target, List<LightSource> lights, Action<Vector3, Vector3, float, string> solid,
            Action<Vector3, float, float, float> flame)
        {
            var rotation = Quaternion.Euler(0, 270, 0);
            foreach (float z in new[] { 4.35f, 6.35f })
            {
                foreach (float y in new[] { .75f })
                    hallMesh.Add("rack", new Vector3(HallWallX - .02f, y, z), rotation, new Vector3(.86f, 1.32f, 1), 1);
            }

            foreach (float z in bayCenterZ)
                hallMesh.Add("window", new Vector3(HallWallX - .02f, z == bayCenterZ[2] ? 2.75f : 2.65f, z), rotation, .92f, 1);
            // stall, anvil and the forge fire
            propMesh.Add("stall", new Vector3(9.6f, 0, 6.35f), rotation, 1);
            solid(new Vector3(9.35f, .4f, 6.35f), new Vector3(.7f, .8f, 2.3f), 0, "stall");
            propMesh.Add("anvil", new Vector3(9.7f, 0, 3.2f), Quaternion.Euler(0, 30, 0), 1.1f);
            solid(new Vector3(9.7f, .3f, 3.2f), new Vector3(.6f, .6f, .6f), 0, "anvil");
            propMesh.Add("barrel", new Vector3(11.2f, 0, 1.35f), Quaternion.identity, 1.1f);
            propMesh.Add("crate", new Vector3(8.6f, 0, 7.75f), Quaternion.Euler(0, 20, 0), 1);
            propMesh.Add("goldpile", new Vector3(9.4f, 0, 7.7f), Quaternion.identity, 1.0f);
            solid(new Vector3(8.6f, .38f, 7.75f), new Vector3(.75f, .76f, .75f), 20, "crate");
            // upgrades: books, potions and a great crystal
            foreach (float z in new[] { -.95f, .35f })
            {
                hallMesh.Add("bookcase", new Vector3(11.75f, 0, z), rotation, 1);
                solid(new Vector3(11.75f, 1.05f, z), new Vector3(.5f, 2.2f, 1.3f), 0, "books");
            }

            hallMesh.Add("potions", new Vector3(HallWallX - .10f, 2.35f, -.30f), rotation, 1.1f, 1);
            propMesh.Add("crystal_big", new Vector3(10.9f, 0, -2.0f), Quaternion.Euler(0, 50, 0), .95f);
            solid(new Vector3(10.9f, .7f, -2.0f), new Vector3(.9f, 1.4f, .9f), 0, "crystal");
            Glow(lights, new Vector3(10.5f, 1.1f, -1.9f), new Color(.40f, .85f, 1.1f), 4.5f, .30f);
            hallMesh.Add("table", new Vector3(10.2f, 0, .4f), Quaternion.Euler(0, 90, 0), .82f);
            solid(new Vector3(10.2f, .27f, .4f), new Vector3(.76f, .54f, 1.72f), 0, "table");
            hallMesh.Add("candles", new Vector3(10.2f, .565f, 1.0f), Quaternion.identity, .7f, 1);
            flames.Add((new Vector3(10.2f, .565f + .24f, 1.0f), .03f, 0, biome.torch));
            mg.Add("r_orb", new Vector3(10.2f, .565f, .30f), Quaternion.identity, 1.2f, 1);
            mg.Add("r_glass", new Vector3(10.25f, .565f, -.20f), Quaternion.identity, 1.0f, 1);
            // the armoury has its own carpet of light
            hallMesh.Add("crossed", new Vector3(HallWallX - .325f, 4.35f, 7.4f), rotation, 1.1f, 1);
            hallMesh.Add("crossed", new Vector3(HallWallX - .325f, 4.35f, 2.6f), rotation, 1.1f, 1);
            foreach (float z in new[] { 12.2f })
            {
                var point = new Vector3(11.45f, 0, z + .6f);
                propMesh.Add("brazier", point, Quaternion.identity, .95f);
                flame(point + Vector3.up * .82f, .22f, 6.5f, .95f);
                solid(point + Vector3.up * .4f, new Vector3(.45f, .8f, .45f), 0, "brazier");
            }

            // the dressing corner
            hallMesh.Add("dais", new Vector3(9.4f, -.30f, bayCenterZ[0]), Quaternion.identity, new Vector3(.62f, .62f, .62f));
            hallMesh.Add("bookcase", new Vector3(11.75f, 0, -5.9f), rotation, 1);
            solid(new Vector3(11.75f, 1.05f, -5.9f), new Vector3(.5f, 2.2f, 1.3f), 0, "books");
            propMesh.Add("chest_base", new Vector3(11.4f, 0, -3.6f), Quaternion.Euler(0, 250, 0), 1.0f);
            propMesh.Add("chest_lid", new Vector3(11.4f, .34f, -3.6f) + Quaternion.Euler(0, 250, 0) * new Vector3(0, .10f, -.22f),
                Quaternion.Euler(0, 250, 0) * Quaternion.Euler(-70, 0, 0), 1.0f);
            mi.Add("h_crown", new Vector3(11.4f, .44f, -3.6f), Quaternion.Euler(20, 0, 10), 1.1f, 1);
            mi.Add("h_straw", new Vector3(11.45f, .42f, -3.85f), Quaternion.Euler(-20, 0, 30), 1, 1);
        }

        static void BackSide(Transform target, List<LightSource> lights, Action<Vector3, Vector3, float, string> solid)
        {
            hallMesh.Add("throne", new Vector3(0, 0, -9.2f), Quaternion.identity, 1.18f);
            solid(new Vector3(0, 1.5f, -9.35f), new Vector3(1.4f, 3.2f, 1.1f), 0, "throne");
            hallMesh.Add("dais", new Vector3(0, 0, -6.6f), Quaternion.identity, .72f);
            solid(new Vector3(0, .17f, -6.6f), new Vector3(1.5f, .34f, 1.5f), 45, "dais");
            solid(new Vector3(0, .45f, -6.6f), new Vector3(.45f, .7f, .45f), 0, "stand");
            foreach (int s in new[] { -1, 1 })
            {
                propMesh.Add("goldpile", new Vector3(s * 1.45f, 0, -8.5f), Quaternion.Euler(0, s * 50, 0), 1.25f);
                hallMesh.Add("longbanner", new Vector3(s * 1.75f, 2.6f, HallBackZ + .10f), Quaternion.identity, new Vector3(.9f, 1.05f, 1),
                    1);
            }

            foreach (float x in new[] { 7.4f, 9.6f })
            {
                hallMesh.Add("table", new Vector3(x, 0, -9.0f), Quaternion.identity, new Vector3(1, 1, .9f));
                solid(new Vector3(x, .33f, -9.0f), new Vector3(2.1f, .66f, .85f), 0, "table");
            }

            hallMesh.Add("target", new Vector3(11.2f, 0, -7.7f), Quaternion.Euler(0, 285, 0), 1);
            hallMesh.Add("lantern", new Vector3(8.7f, 6.4f, -6.5f), Quaternion.identity, 1.8f, 1);
            hallMesh.Add("lantern", new Vector3(-8.7f, 6.4f, -7.4f), Quaternion.identity, 1.8f, 1);
            hallMesh.Add("lantern", new Vector3(8.7f, 6.4f, 9.8f), Quaternion.identity, 1.8f, 1);
            hallMesh.Add("lantern", new Vector3(8.7f, 6.4f, .2f), Quaternion.identity, 1.8f, 1);
        }
    }
}
