using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Builds the castle hall step by step.</summary>
    public static partial class World
    {
        /// <summary>Builds the castle hall in one go.</summary>
        public static Transform BuildCamp()
        {
            var campSteps = CampSteps();
            while (campSteps.MoveNext())
            {
            }

            return CampRoot;
        }

        public static Transform CampRoot { get; private set; }

        /// <summary>Builds the castle hall piece by piece, so the loading sign keeps moving.</summary>
        public static IEnumerator CampSteps()
        {
            var target = CampRoot = NewRoot("Castle");
            biome = Biome.Camp;
            lava = false;
            Mats();
            HallMats();
            Atmosphere.Use(biome);
            var lightSources = new List<LightSource>();
            flames.Clear();
            foreach (var mesh in new[] { wallMesh, floorMesh, propMesh, hallMesh, carpetMesh, vaultMesh, mk, mg, mi })
                mesh.Clear();
            sv.Clear();
            sc.Clear();
            si.Clear();
            su.Clear();
            pv.Clear();
            pc.Clear();
            pi.Clear();
            pu.Clear();
            beams.Clear();
            LitMeshBuilder.sun = Color.black;
            var back = Quaternion.Euler(0, 180, 0);
            var random = new SeededRandom(77);
            void Solid(Vector3 center, Vector3 start, float yaw = 0, string name = "stone")
            {
                var box = Helpers.NewBoxCollider(target, center, start,
                    name is "bowl" or "furnace" or "column" or "gate" or "statue" or "portal" or "books" or "brazier" or "bench" or "crate" or "table" or "anvil" or "crystal" or "throne" or "dais" ? GameConstants.Bulk : GameConstants.World, name);
                if (yaw != 0)
                    box.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            }

            void Flame(Vector3 point, float s, float range, float k = 1)
            {
                flames.Add((point, s, 0, biome.torch));
                if (range > 0)
                    lightSources.Add(new LightSource(point + Vector3.up * .3f, biome.torch * k, range));
            }

            void Halo(Vector3 point, float s, float k = 1) => flames.Add((point, s, 1, biome.torch * k));
            // ----- lights first
            foreach (float z in columnZ)
            {
                for (int s = -1; s <= 1; s += 2)
                    Torch(lightSources, new Vector3(s * (ColumnX - .40f), 2.25f, z), new Vector3(-s, 0, 0), 1.15f);
            }

            foreach (float z in new[] { bayCenterZ[0], bayCenterZ[2] - 2.4f, bayCenterZ[3] })
            {
                var point = new Vector3(0, 6.1f, z);
                hallMesh.Add("chandelier", point, Quaternion.Euler(0, z * 20, 0), 1.45f, 1);
                propMesh.Add("chain", point + Vector3.up * 7.2f, Quaternion.identity, new Vector3(1.2f, 1.9f, 1.2f), 1);
                lightSources.Add(new LightSource(point + Vector3.down * .25f, biome.torch * 1.15f, 13));
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45 * Mathf.Deg2Rad;
                    Halo(point + Quaternion.Euler(0, z * 20, 0) * (Helpers.OnCircle(angle, .92f) + Vector3.up * .30f) * 1.45f, .10f, .8f);
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var point = new Vector3(s * 3.3f, 0, 5.0f);
                hallMesh.Add("firebowl", point, Quaternion.Euler(0, s * 30, 0), 1.0f);
                Flame(point + new Vector3(0, .80f, 0), .46f, 11, 1.35f);
                Flame(point + new Vector3(.26f, .76f, .18f), .28f, 0);
                Flame(point + new Vector3(-.24f, .76f, -.20f), .30f, 0);
                Solid(point + Vector3.up * .5f, new Vector3(1.35f, 1.0f, 1.35f), 0, "bowl");
            }

            var furn = new[] { (new Vector3(-11.15f, 0, bayCenterZ[0]), 90f), (new Vector3(11.15f, 0, 2.75f), 270f) };
            foreach (var(point, y)in furn)
            {
                var rotation = Quaternion.Euler(0, y, 0);
                hallMesh.Add("furnace", point, rotation, 1.15f);
                Flame(point + rotation * new Vector3(0, .42f, .25f), .30f, 7.5f, 1.2f);
                Solid(point + Vector3.up * 1.2f, new Vector3(1.3f, 2.4f, 1.7f), 0, "furnace");
            }

            for (int i = 0; i < 3; i++)
            {
                var point = PortalAt(i);
                var color = Biome.All[i].accent;
                lightSources.Add(new LightSource(point + new Vector3(1.3f, 2.0f, 0), color * 1.25f, 7.5f));
            }

            lightSources.Add(new LightSource(new Vector3(0, 1.9f, 11.2f), new Color(1.5f, 1.05f, .45f), 7));
            foreach (var(point, s, y)in new[]
            {
                (new Vector3(-2.0f, 0, -9.0f), 1.5f, 1.0f),
                (new Vector3(2.0f, 0, -9.0f), 1.5f, 1.0f),
                (new Vector3(8.5f, .69f, -9.0f), .8f, .7f),
                (new Vector3(-9.2f, .69f, bayCenterZ[0]), .8f, .6f),
                (new Vector3(10.95f, 0, 7.0f), 1.2f, .7f),
                (new Vector3(9.2f, 0, -7.6f), 1.2f, .7f)
            })
            {
                hallMesh.Add("candles", point, Quaternion.Euler(0, point.x * 50, 0), s, 1);
                foreach (var offset in new[] { new Vector3(0, .34f, 0), new Vector3(.10f, .23f, .04f), new Vector3(-.09f, .27f, .05f) })
                    flames.Add((point + Quaternion.Euler(0, point.x * 50, 0) * offset * s, .035f * s, 0, biome.torch));
                Halo(point + Vector3.up * .30f * s, .16f * s, .9f);
                lightSources.Add(new LightSource(point + Vector3.up * (.45f * s), biome.torch * y, 4.2f));
            }

            // ----- sunbeams from the high windows on the right
            var colors = new[] { new Color(1, .82f, .52f), new Color(1, .66f, .50f), new Color(.70f, .82f, 1), new Color(1, .84f, .50f) };
            var direction = new Vector3(-.72f, -1, .10f).normalized;
            for (int i = 0; i < 4; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var point = new Vector3(s * (ColumnX - Half - .01f), 7.95f, bayCenterZ[i]);
                    hallMesh.Add("window", point, Quaternion.Euler(0, s * -90, 0), .80f, 1);
                    if (s > 0)
                        Beam(lightSources, point + new Vector3(-.12f, 1.25f, 0), .46f, 1.05f, direction, colors[i]);
                }
            }

            yield return null;
            if (!target)
                yield break; // ----- floor and carpets
            hallOcc.Clear();
            foreach (float z in columnZ)
            {
                for (int s = -1; s <= 1; s += 2)
                    hallOcc.Add(new Vector4(s * ColumnX, z, .40f, 5));
            }

            Rect(floorMesh, new Vector3(-HallWallX, 0, HallBackZ), Vector3.right * (HallWallX * 2),
                Vector3.forward * (HallFrontZ - HallBackZ), Vector3.up * 50, 2.8f, FloorShade, .62f);
            for (int i = 0; i < floorMesh.tangents.Count; i++)
                floorMesh.tangents[i] = new Vector4(1, 0, 0, -1);
            void Rug(float x0, float z0, float x1, float z1, float y = .014f)
            {
                int count = carpetMesh.vertices.Count;
                Rect(carpetMesh, new Vector3(x0, y, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), Vector3.up * 50, 2.6f,
                    FloorShade, .65f);
                for (int i = count; i < carpetMesh.tangents.Count; i++)
                    carpetMesh.tangents[i] = new Vector4(1, 0, 0, -1);
                foreach (float x in new[] { x0, x1 })
                    AddBeam(mk, new Vector3(x, y * .5f, (z0 + z1) * .5f), new Vector3(.035f, y * .5f + .006f, (z1 - z0) * .5f), 1.6f,
                        vector => 1.25f, false);
                foreach (float z in new[] { z0, z1 })
                    AddBeam(mk, new Vector3((x0 + x1) * .5f, y * .5f, z), new Vector3((x1 - x0) * .5f, y * .5f + .006f, .035f), 1.6f,
                        vector => 1.25f, false);
            }

            Rug(-1.3f, -7.8f, 1.3f, 11.6f);
            Rug(-10.0f, 4.1f, -1.3f, 5.9f, .012f);
            Rug(1.3f, 4.1f, 9.4f, 5.9f, .012f);
            Rug(-10.4f, -6.2f, -7.4f, -3.0f, .012f);
            Rug(7.2f, -6.0f, 10.6f, -3.4f, .012f);
            Helpers.NewBoxCollider(target, Vector3.down * .5f, new Vector3(30, 1, 30), GameConstants.World, "floor");
            yield return null;
            if (!target)
                yield break; // ----- columns, arches and the walls above them
            foreach (float z in columnZ)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    hallMesh.Add("column", new Vector3(s * ColumnX, 0, z), Quaternion.Euler(0, s > 0 ? 0 : 90, 0), 1);
                    Solid(new Vector3(s * ColumnX, 2.6f, z), new Vector3(.86f, 5.2f, .86f), 0, "column");
                    hallMesh.Add("longbanner", new Vector3(s * (ColumnX - Half - .06f), 6.35f, z), Quaternion.Euler(0, s * -90, 0),
                        new Vector3(1.15f, 1.32f, 1.2f), 1);
                }
            }

            for (int s = -1; s <= 1; s += 2)
            {
                float X = s * ColumnX;
                for (int k = 0; k < 4; k++)
                {
                    float z0 = columnZ[k];
                    float z1 = columnZ[k + 1];
                    float zc = bayCenterZ[k];
                    float R = 1.80f;
                    var curve = new List<Vector2> { new Vector2(z0, Arc) };
                    for (int i = 0; i <= 16; i++)
                    {
                        float angle = Mathf.PI * (1 - i / 16f);
                        curve.Add(new Vector2(zc + R * Mathf.Cos(angle), Arc + R * 1.12f * Mathf.Sin(angle)));
                    }

                    curve.Add(new Vector2(z1, Arc));
                    int nu = curve.Count - 1;
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float x = X + e * Half;
                        Surf(wallMesh, nu, 5, (angle, b) =>
                        {
                            var c = curve[Mathf.Min(nu, Mathf.RoundToInt(angle * nu))];
                            return new Vector3(x, Mathf.Lerp(c.y, e == -s ? HallWallTop + .1f : 7.9f, b), c.x);
                        }, new Vector3(X + e * 50, 7, zc), 2.6f, WallShade, true);
                    }

                    Vector3 On(float angle, float rr, float x)
                    {
                        float q = Mathf.PI * (1 - angle);
                        return new Vector3(x, Arc + rr * 1.12f * Mathf.Sin(q), zc + rr * Mathf.Cos(q));
                    }

                    Surf(wallMesh, 16, 2, (angle, b) => On(angle, R, X + (b * 2 - 1) * Half), new Vector3(X, Arc, zc), 1.3f, EvenShade);
                    float x0 = X - s * Half;
                    float x1 = X - s * (Half + .09f);
                    Surf(wallMesh, 18, 1, (angle, b) => On(angle, R - .03f + b * .44f, x1), new Vector3(0, 6, zc), 1.15f, vector => 1.12f);
                    Surf(wallMesh, 18, 1, (angle, b) => On(angle, R + .41f, Mathf.Lerp(x0, x1, b)), new Vector3(0, 40, zc), 1.15f,
                        vector => 1);
                    Surf(wallMesh, 18, 1, (angle, b) => On(angle, R - .03f, Mathf.Lerp(x0, x1, b)), new Vector3(0, Arc, zc), 1.15f,
                        vector => .8f);
                }

                foreach (var(z0, z1)in new[] { (HallBackZ, columnZ[0]), (columnZ[4], HallFrontZ) })
                    AddBeam(wallMesh, new Vector3(X, (Arc + HallWallTop) * .5f, (z0 + z1) * .5f),
                        new Vector3(Half, (HallWallTop - Arc) * .5f + .05f, (z1 - z0) * .5f), 2.6f, WallShade);
                AddBeam(wallMesh, new Vector3(s * (ColumnX - Half - .07f), 7.76f, 2), new Vector3(.07f, .10f, 12), 1.3f, vector => 1.1f);
                AddBeam(wallMesh, new Vector3(s * (ColumnX - Half - .10f), HallWallTop, 2), new Vector3(.12f, .14f, 12), 1.3f,
                    vector => 1.05f);
                Solid(new Vector3(X, 10.6f, 2), new Vector3(.84f, 6.4f, 24));
                Region(target, s < 0 ? "nave left" : "nave right", lightSources);
                yield return null;
                if (!target)
                    yield break;
            }

            // ----- the starry ceiling with stone ribs
            float W = ColumnX - Half;
            Vector3 Va(float angle, float z)
            {
                float q = angle * Mathf.PI;
                return new Vector3(-W * Mathf.Cos(q), HallWallTop + Vh * Mathf.Pow(Mathf.Max(0, Mathf.Sin(q)), .88f), z);
            }

            Vector3 In(Vector3 point) => (new Vector3(0, HallWallTop - 1, point.z) - point).normalized;
            Surf(vaultMesh, 22, 26, (angle, b) => Va(angle, Mathf.Lerp(HallBackZ, HallFrontZ, b)), new Vector3(0, 6, 2), 2.8f, SkyShade);
            foreach (float z in columnZ)
            {
                float q = z;
                AddRib(wallMesh, 20, angle => Va(angle, q), In, .52f, .24f, 1.3f, vector => 1.1f);
            }

            AddRib(wallMesh, 24, angle => Va(.5f, Mathf.Lerp(HallBackZ, HallFrontZ, angle)), point => Vector3.down, .26f, .16f, 1.3f,
                vector => 1.1f);
            for (int k = 0; k < 4; k++)
            {
                float z0 = columnZ[k];
                float z1 = columnZ[k + 1];
                AddRib(wallMesh, 18, angle => Va(angle, Mathf.Lerp(z0, z1, angle)), In, .22f, .15f, 1.3f, vector => 1.1f);
                AddRib(wallMesh, 18, angle => Va(angle, Mathf.Lerp(z1, z0, angle)), In, .22f, .15f, 1.3f, vector => 1.1f);
                hallMesh.Add("crest", new Vector3(0, HallWallTop + Vh - .20f, bayCenterZ[k]),
                    Quaternion.LookRotation(Vector3.down, Vector3.back), .62f, 1);
            }

            AddMeshObject(target, "ceiling", vaultMesh, vaultM, lightSources, noOcc, Vector3.zero);
            Solid(new Vector3(0, HallWallTop + Vh + .5f, 2), new Vector3(12, .6f, 26), 0, "ceiling");
            yield return null;
            if (!target)
                yield break; // ----- end walls with the great gate and the tall windows
            Rect(wallMesh, new Vector3(-ColumnX, 0, HallFrontZ), Vector3.right * (ColumnX * 2), Vector3.up * (HallWallTop + Vh),
                Vector3.zero, 2.6f, WallShade);
            Rect(wallMesh, new Vector3(-ColumnX, 0, HallBackZ), Vector3.right * (ColumnX * 2), Vector3.up * (HallWallTop + Vh),
                Vector3.zero, 2.6f, WallShade);
            AddBeam(wallMesh, new Vector3(0, .24f, HallFrontZ - .08f), new Vector3(ColumnX, .24f, .08f), 1.3f, FloorShade);
            AddBeam(wallMesh, new Vector3(0, .24f, HallBackZ + .08f), new Vector3(ColumnX, .24f, .08f), 1.3f, FloorShade);
            propMesh.Add("gate", new Vector3(0, 0, 13.55f), back, 1.42f);
            Solid(new Vector3(0, 4.4f, 13.0f), new Vector3(4.6f, 3.0f, 2.2f), 0, "gate");
            for (int s = -1; s <= 1; s += 2)
            {
                Solid(new Vector3(s * 2.45f, 1.8f, 13.1f), new Vector3(1.55f, 3.6f, 1.9f), 0, "gate");
                hallMesh.Add("statue", new Vector3(s * 4.0f, 0, 11.2f), Quaternion.Euler(0, 180 + s * 18, 0), 1.42f);
                Solid(new Vector3(s * 4.0f, 1.7f, 11.2f), new Vector3(1.55f, 3.4f, 1.35f), s * 18, "statue");
                hallMesh.Add("window", new Vector3(s * 2.75f, 7.0f, HallFrontZ - .03f), back, new Vector3(1.10f, 1.18f, 1), 1);
            }

            hallMesh.Add("window", new Vector3(0, 7.2f, HallFrontZ - .03f), back, new Vector3(1.45f, 1.52f, 1), 1);
            hallMesh.Add("window", new Vector3(0, 5.0f, HallBackZ + .03f), Quaternion.identity, new Vector3(1.75f, 1.85f, 1), 1);
            DoorSolids(Solid);
            Solid(new Vector3(0, 7, HallBackZ - .5f), new Vector3(26, 16, 1), 0, "wall");
            Swirl(target, new Vector3(0, 1.35f, 13.75f), 180, 3.2f, 2.9f, new Color(1, .66f, .22f), new Color(1, .95f, .7f), false, .95f);
            Region(target, "ends", lightSources);
            yield return null;
            if (!target)
                yield break; // ----- the side aisles: outer walls, wooden ceilings
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * HallWallX;
                var mid = new Vector3(0, 3, 2);
                Rect(wallMesh, new Vector3(x, 0, HallBackZ), Vector3.forward * (HallFrontZ - HallBackZ), Vector3.up * 6.0f, mid, 2.6f,
                    WallShade, .9f, .35f);
                foreach (float z in new[] { HallBackZ, HallFrontZ })
                {
                    if (z == HallFrontZ)
                    {
                        if (s > 0)
                            DoorWall(mid, ColumnX, HallWallX, DoorX);
                        else
                            DoorWall(mid, -HallWallX, -ColumnX, ModX);
                        continue;
                    }

                    Rect(wallMesh, new Vector3(s > 0 ? ColumnX : -HallWallX, 0, z), Vector3.right * (HallWallX - ColumnX),
                        Vector3.up * 7.9f, mid, 2.6f, WallShade, .9f, .35f);
                    AddBeam(wallMesh, new Vector3(s * (ColumnX + HallWallX) * .5f, .24f, z == HallBackZ ? z + .07f : z - .07f),
                        new Vector3((HallWallX - ColumnX) * .5f, .24f, .07f), 1.3f, FloorShade);
                }

                AddBeam(wallMesh, new Vector3(x - s * .07f, .24f, 2), new Vector3(.07f, .24f, 12), 1.3f, FloorShade);
                AddBeam(wallMesh, new Vector3(x - s * .08f, 5.55f, 2), new Vector3(.08f, .12f, 12), 1.3f, WallShade);
                foreach (float z in columnZ)
                    AddBeam(wallMesh, new Vector3(x - s * .14f, 2.9f, z), new Vector3(.16f, 2.9f, .34f), 1.3f, WallShade);
                Vector3 Rf(float angle, float z) => new Vector3(s * Mathf.Lerp(ColumnX + Half - .05f, HallWallX, angle),
                    Mathf.Lerp(7.75f, 5.95f, angle), z);
                Surf(mk, 8, 24, (angle, b) => Rf(angle, Mathf.Lerp(HallBackZ, HallFrontZ, b)), new Vector3(s * 8, 0, 2), 2.0f, EvenShade);
                for (int i = 0; i <= 10; i++)
                {
                    float z = Mathf.Lerp(HallBackZ + .2f, HallFrontZ - .2f, i / 10f);
                    AddRib(mk, 5, angle => Rf(angle, z), point => Vector3.down, .24f, .26f, 1.6f, vector => .95f);
                }

                AddBeam(mk, new Vector3(s * 8.7f, 6.55f, 2), new Vector3(.13f, .15f, 12), 1.6f, vector => .95f);
                Solid(new Vector3(s * (HallWallX + .5f), 5, 2), new Vector3(1, 12, 26), 0, "wall");
                var boxCollider = Helpers.NewBoxCollider(target, new Vector3(s * 8.8f, 7.35f, 2), new Vector3(7.4f, .5f, 26),
                    GameConstants.World, "roof");
                boxCollider.transform.localRotation = Quaternion.Euler(0, 0, -s * 15.5f);
                if (s < 0)
                    PortalSide(target, lightSources, Solid);
                else
                    ShopSide(target, lightSources, Solid, Flame);
                Region(target, s < 0 ? "left aisle" : "right aisle", lightSources);
                yield return null;
                if (!target)
                    yield break;
            }

            BackSide(target, lightSources, Solid);
            Region(target, "back", lightSources);
            Sheets(target);
            Flames(target, Vector3.zero);
            yield return null;
            if (!target)
                yield break;
            OwnerHall(target, lightSources);
            yield return null;
            if (!target)
                yield break;
            ModHalls(target, lightSources);
            Atmosphere.lights.AddRange(lightSources);
            yield return null;
            if (!target)
                yield break; // ----- marble that mirrors the hall
            var panes = new List<(Vector3, Vector3, Color)>();
            for (int i = 0; i < 4; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                    panes.Add((new Vector3(s * HallWallX, 9.2f, bayCenterZ[i]), new Vector3(1, 1.6f, .9f), new Color(1.5f, 1.1f, .9f)));
            }

            panes.Add((new Vector3(0, 9.4f, HallFrontZ), new Vector3(1.5f, 2.6f, 1), new Color(1.6f, 1.2f, .9f)));
            panes.Add((new Vector3(-2.75f, 8.8f, HallFrontZ), new Vector3(.8f, 1.9f, 1), new Color(1.1f, .9f, 1.2f)));
            panes.Add((new Vector3(2.75f, 8.8f, HallFrontZ), new Vector3(.8f, 1.9f, 1), new Color(1.1f, .9f, 1.2f)));
            panes.Add((new Vector3(0, 1.5f, HallFrontZ), new Vector3(1.6f, 1.5f, 1), new Color(2.2f, 1.4f, .5f)));
            for (int i = 0; i < 3; i++)
                panes.Add((new Vector3(-HallWallX, 2, bayCenterZ[3 - i]), new Vector3(1, 1.4f, 1.4f), Biome.All[i].accent * 1.6f));
            Vector3 ec = new Vector3(0, 1.1f, 2);
            Vector3 eh = new Vector3(HallWallX, HallWallTop * .5f, 12);
            Shiny(floorM, ec, eh, Mirror(ec, eh, lightSources, 64, panes), .85f, 0);
            yield return null;
            if (!target)
                yield break;
            AddMeshObject(target, "floor", floorMesh, floorM, lightSources, hallOcc, Vector3.zero);
            yield return null;
            if (!target)
                yield break;
            AddMeshObject(target, "carpet", carpetMesh, carpetM, lightSources, hallOcc, Vector3.zero);
        }

    }
}
