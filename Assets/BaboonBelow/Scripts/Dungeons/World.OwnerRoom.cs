using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Builds the golden room of the owner.</summary>
    public static partial class World
    {
        // ---------- the golden door in the front wall of the castle and the room behind it
        public const float DoorX = 8.5f;
        public const float DoorW = .95f;
        public const float DoorH = 2.6f;
        public const float OwnerRoomMinX = 5.5f;
        public const float OwnerRoomMaxX = 11.5f;
        public const float OwnerRoomMinZ = 14.4f;
        public const float OwnerRoomMaxZ = 21.4f;
        public const float OwnerRoomHeight = 4.3f;
        public static Transform OwnerRoot { get; private set; }

        /// <summary>The front wall of an aisle, with an opening for the door at dx.</summary>
        static void DoorWall(Vector3 mid, float X1, float X2, float DoorX)
        {
            float a = DoorX - DoorW;
            float b = DoorX + DoorW;
            Rect(wallMesh, new Vector3(X1, 0, HallFrontZ), Vector3.right * (a - X1), Vector3.up * 7.9f, mid, 2.6f, WallShade, .9f, .35f);
            Rect(wallMesh, new Vector3(b, 0, HallFrontZ), Vector3.right * (X2 - b), Vector3.up * 7.9f, mid, 2.6f, WallShade, .9f, .35f);
            Rect(wallMesh, new Vector3(a, DoorH, HallFrontZ), Vector3.right * (b - a), Vector3.up * (7.9f - DoorH), mid, 2.6f, WallShade,
                .9f, .35f);
            foreach (var(x0, x1)in new[] { (X1, a - .32f), (b + .32f, X2) })
                AddBeam(wallMesh, new Vector3((x0 + x1) * .5f, .24f, HallFrontZ - .07f), new Vector3((x1 - x0) * .5f, .24f, .07f), 1.3f,
                    FloorShade);
            foreach (float x in new[] { a, b })
                Rect(wallMesh, new Vector3(x, 0, HallFrontZ), Vector3.forward * (OwnerRoomMinZ - HallFrontZ), Vector3.up * DoorH,
                    new Vector3(DoorX, 1, HallFrontZ + .2f), 1.3f, EvenShade);
            Rect(wallMesh, new Vector3(a, DoorH, HallFrontZ), Vector3.right * (b - a), Vector3.forward * (OwnerRoomMinZ - HallFrontZ),
                new Vector3(DoorX, 0, HallFrontZ + .2f), 1.3f, EvenShade);
        }

        static void DoorSolids(Action<Vector3, Vector3, float, string> solid)
        {
            float a = DoorX - DoorW;
            float b = DoorX + DoorW;
            float t = OwnerRoomMinZ - HallFrontZ;
            float z = (OwnerRoomMinZ + HallFrontZ) * .5f;
            ModSolids(solid);
            solid(new Vector3((ModX1 + ColumnX) * .5f, 7, HallFrontZ + .5f), new Vector3(ColumnX - ModX1, 16, 1), 0, "wall");
            solid(new Vector3((ColumnX + a) * .5f, 7, z), new Vector3(a - ColumnX, 16, t), 0, "wall");
            solid(new Vector3((b + 13) * .5f, 7, z), new Vector3(13 - b, 16, t), 0, "wall");
            solid(new Vector3(DoorX, (DoorH + 15) * .5f, z), new Vector3(b - a + .1f, 15 - DoorH, t), 0, "wall");
        }

        static float OwnerRoomShade(Vector3 point)
        {
            float distance = Mathf.Min(Mathf.Min(point.x - OwnerRoomMinX, OwnerRoomMaxX - point.x),
                Mathf.Min(point.z - OwnerRoomMinZ, OwnerRoomMaxZ - point.z));
            return point.y < .5f && distance > .05f ? Mathf.Lerp(.55f, 1, Mathf.Clamp01(distance / 1.3f))
                : Mathf.Lerp(.60f, 1, Mathf.Clamp01(point.y / 1.2f)) * Mathf.Lerp(1, .78f, Mathf.Clamp01((point.y - 3.1f) / 1.2f));
        }

        /// <summary>Red carpet, throne, gold and candle light. Has its own lamps, so nothing of it shines through the wall.</summary>
        static void OwnerHall(Transform target, List<LightSource> all)
        {
            var o = OwnerRoot = new GameObject("Owner room").transform;
            o.SetParent(target, false);
            var lights = new List<LightSource>();
            float mx = (OwnerRoomMinX + OwnerRoomMaxX) * .5f;
            float mz = (OwnerRoomMinZ + OwnerRoomMaxZ) * .5f;
            float width = OwnerRoomMaxX - OwnerRoomMinX;
            float length = OwnerRoomMaxZ - OwnerRoomMinZ;
            var mid = new Vector3(mx, 1.8f, mz);
            var back = Quaternion.Euler(0, 180, 0);
            var stone = Tile("hall_wall", Color.white);
            stone.SetColor(ShaderIds.Tint, new Color(.78f, .55f, .72f));
            void Solid(Vector3 center, Vector3 start, float yaw = 0)
            {
                var box = Helpers.NewBoxCollider(o, center, start, GameConstants.World, "owner");
                if (yaw != 0)
                    box.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            }

            // light: a chandelier, two fires and candles
            var ch = new Vector3(mx, 3.35f, mz - .3f);
            hallMesh.Add("chandelier", ch, Quaternion.Euler(0, 20, 0), .85f, 1);
            lights.Add(new LightSource(ch + Vector3.down * .3f, biome.torch * 1.25f, 9));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45 * Mathf.Deg2Rad;
                flames.Add((ch + Quaternion.Euler(0, 20, 0) * (Helpers.OnCircle(angle, .92f) + Vector3.up * .30f) * .85f, .08f, 1,
                    biome.torch * .8f));
            }

            foreach (int s in new[] { -1, 1 })
            {
                var point = new Vector3(mx + s * 2.55f, 0, OwnerRoomMinZ + .55f);
                propMesh.Add("brazier", point, Quaternion.Euler(0, s * 40, 0), .95f);
                flames.Add((point + Vector3.up * .82f, .22f, 0, biome.torch));
                lights.Add(new LightSource(point + new Vector3(-s * .3f, 1.15f, .3f), biome.torch, 5.5f));
                Solid(point + Vector3.up * .4f, new Vector3(.45f, .8f, .45f));
            }

            lights.Add(new LightSource(new Vector3(mx, 2.6f, OwnerRoomMaxZ - 2.4f), new Color(1.5f, 1.05f, .50f), 5.5f));
            lights.Add(new LightSource(new Vector3(mx - 2, 1.7f, 17.0f), new Color(1.1f, .35f, .30f), 3.2f));
            lights.Add(new LightSource(new Vector3(mx + 2, 1.9f, 17.6f), new Color(.45f, .55f, 1.15f), 3.4f));
            // walls, floor, ceiling
            var litMeshBuilder = new LitMeshBuilder();
            Rect(litMeshBuilder, new Vector3(OwnerRoomMinX, 0, OwnerRoomMinZ), Vector3.forward * length, Vector3.up * OwnerRoomHeight, mid,
                2.6f, OwnerRoomShade);
            Rect(litMeshBuilder, new Vector3(OwnerRoomMaxX, 0, OwnerRoomMinZ), Vector3.forward * length, Vector3.up * OwnerRoomHeight, mid,
                2.6f, OwnerRoomShade);
            Rect(litMeshBuilder, new Vector3(OwnerRoomMinX, 0, OwnerRoomMaxZ), Vector3.right * width, Vector3.up * OwnerRoomHeight, mid,
                2.6f, OwnerRoomShade);
            float a0 = DoorX - DoorW;
            float b0 = DoorX + DoorW;
            Rect(litMeshBuilder, new Vector3(OwnerRoomMinX, 0, OwnerRoomMinZ), Vector3.right * (a0 - OwnerRoomMinX),
                Vector3.up * OwnerRoomHeight, mid, 2.6f, OwnerRoomShade);
            Rect(litMeshBuilder, new Vector3(b0, 0, OwnerRoomMinZ), Vector3.right * (OwnerRoomMaxX - b0), Vector3.up * OwnerRoomHeight, mid,
                2.6f, OwnerRoomShade);
            Rect(litMeshBuilder, new Vector3(a0, DoorH, OwnerRoomMinZ), Vector3.right * (b0 - a0), Vector3.up * (OwnerRoomHeight - DoorH),
                mid, 2.6f, OwnerRoomShade);
            AddMeshObject(o, "owner stone", litMeshBuilder, stone, lights, noOcc, Vector3.zero);
            var fl = new LitMeshBuilder();
            Rect(fl, new Vector3(OwnerRoomMinX, 0, HallFrontZ), Vector3.right * width, Vector3.forward * (OwnerRoomMaxZ - HallFrontZ), mid,
                2.8f, OwnerRoomShade, .62f);
            for (int i = 0; i < fl.tangents.Count; i++)
                fl.tangents[i] = new Vector4(1, 0, 0, -1);
            AddMeshObject(o, "owner floor", fl, Tile("hall_floor", Color.white), lights, noOcc, Vector3.zero);
            var cl = new LitMeshBuilder();
            Rect(cl, new Vector3(OwnerRoomMinX, OwnerRoomHeight, OwnerRoomMinZ), Vector3.right * width, Vector3.forward * length, mid, 2.4f,
                point => .9f);
            AddMeshObject(o, "owner ceiling", cl, vaultM, lights, noOcc, Vector3.zero);
            foreach (float z in new[] { OwnerRoomMinZ + .12f, mz, OwnerRoomMaxZ - .12f })
                AddBeam(mk, new Vector3(mx, OwnerRoomHeight - .10f, z), new Vector3(width * .5f, .10f, .12f), 1.6f, vector => .95f);
            foreach (float x in new[] { OwnerRoomMinX + .10f, OwnerRoomMaxX - .10f })
                AddBeam(mk, new Vector3(x, OwnerRoomHeight - .10f, mz), new Vector3(.10f, .10f, length * .5f), 1.6f, vector => .95f);
            foreach (float x in new[] { OwnerRoomMinX + .05f, OwnerRoomMaxX - .05f })
                AddBeam(mk, new Vector3(x, .14f, mz), new Vector3(.05f, .14f, length * .5f), 1.6f, OwnerRoomShade);
            AddBeam(mk, new Vector3(mx, .14f, OwnerRoomMaxZ - .05f), new Vector3(width * .5f, .14f, .05f), 1.6f, OwnerRoomShade);
            var oc = new LitMeshBuilder(); // a red carpet that runs up to the throne
            void Rug(float x0, float z0, float x1, float z1, float y)
            {
                int count = oc.vertices.Count;
                Rect(oc, new Vector3(x0, y, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), Vector3.up * 50, 2.6f,
                    OwnerRoomShade, .65f);
                for (int i = count; i < oc.tangents.Count; i++)
                    oc.tangents[i] = new Vector4(1, 0, 0, -1);
                foreach (float x in new[] { x0, x1 })
                    AddBeam(mk, new Vector3(x, y - .004f, (z0 + z1) * .5f), new Vector3(.03f, .012f, (z1 - z0) * .5f), 1.6f,
                        vector => 1.25f, false);
            }

            float sz = OwnerRoomMaxZ - 2.05f;
            Rug(mx - .85f, HallFrontZ + .02f, mx + .85f, sz, .014f);
            AddBeam(wallMesh, new Vector3(mx, .13f, (sz + OwnerRoomMaxZ) * .5f), new Vector3(1.75f, .13f, (OwnerRoomMaxZ - sz) * .5f), 1.3f,
                OwnerRoomShade);
            Rug(mx - .85f, sz + .02f, mx + .85f, OwnerRoomMaxZ - .5f, .274f);
            AddMeshObject(o, "owner carpet", oc, carpetM, lights, noOcc, Vector3.zero);
            Solid(new Vector3(mx, .13f, (sz + OwnerRoomMaxZ) * .5f), new Vector3(3.5f, .26f, OwnerRoomMaxZ - sz));
            var th = new Vector3(mx, .26f, OwnerRoomMaxZ - .72f);
            hallMesh.Add("throne", th, back, 1.05f);
            Solid(th + new Vector3(0, 1.3f, .12f), new Vector3(1.25f, 2.7f, .95f));
            hallMesh.Add("crest", new Vector3(mx, 3.62f, OwnerRoomMaxZ - .05f), back, .62f, 1);
            foreach (int s in new[] { -1, 1 })
            {
                hallMesh.Add("window", new Vector3(mx + s * 2.15f, 1.25f, OwnerRoomMaxZ - .02f), back, .66f, 1);
                campMesh.Add("coins_heap", new Vector3(mx + s * 2.35f, 0, OwnerRoomMaxZ - .75f), Quaternion.Euler(0, s * 60, 0), 1.45f);
                campMesh.Add("coins_heap", new Vector3(mx + s * 1.45f, .25f, OwnerRoomMaxZ - .45f), Quaternion.Euler(0, s * 110, 0), .75f);
                Solid(new Vector3(mx + s * 2.4f, .22f, OwnerRoomMaxZ - .7f), new Vector3(1.0f, .44f, 1.0f));
                mi.Add("i_golden", new Vector3(mx + s * 2.3f, .72f, OwnerRoomMaxZ - .85f), Quaternion.Euler(30, s * 50, 20), 1.5f, 1);
                mi.Add("i_golden", new Vector3(mx + s * 2.62f, .52f, OwnerRoomMaxZ - 1.05f), Quaternion.Euler(60, s * 10, 0), 1.3f, 1);
                foreach (float z in new[] { OwnerRoomMinZ + 1.75f, OwnerRoomMaxZ - 1.9f })
                    hallMesh.Add("longbanner", new Vector3(s < 0 ? OwnerRoomMinX + .07f : OwnerRoomMaxX - .07f, 2.0f, z),
                        Quaternion.Euler(0, s * -90, 0), new Vector3(.8f, .92f, 1), 1);
                hallMesh.Add("candles", new Vector3(mx + s * 1.5f, .26f, sz + .25f), Quaternion.Euler(0, s * 50, 0), 1.0f, 1);
                foreach (var center in new[] { new Vector3(0, .34f, 0), new Vector3(.10f, .23f, .04f), new Vector3(-.09f, .27f, .05f) })
                    flames.Add((new Vector3(mx + s * 1.5f, .26f, sz + .25f) + Quaternion.Euler(0, s * 50, 0) * center, .035f, 0,
                        biome.torch));
            }

            mg.Add("r_cup", new Vector3(mx - 2.0f, .64f, OwnerRoomMaxZ - 1.05f), Quaternion.Euler(20, 0, 25), 1.2f, 1);
            mg.Add("r_orb", new Vector3(mx + 2.05f, .56f, OwnerRoomMaxZ - 1.15f), Quaternion.identity, 1.2f, 1);
            propMesh.Add("pedestal", new Vector3(OwnerRoomMinX + .95f, 0, 16.3f), Quaternion.Euler(0, 90, 0), .92f);
            Solid(new Vector3(OwnerRoomMinX + .95f, .42f, 16.3f), new Vector3(.62f, .84f, .62f));
            hallMesh.Add("dais", new Vector3(OwnerRoomMinX + 1.25f, -.10f, 18.55f), Quaternion.identity, .52f);
            Solid(new Vector3(OwnerRoomMinX + 1.25f, .10f, 18.55f), new Vector3(1.05f, .20f, 1.05f), 45);
            Region(o, "owner", lights);
            Flames(o, Vector3.zero);
            foreach (var(center, start)in new[]
            {
                (new Vector3(OwnerRoomMinX - .5f, 2.4f, 18), new Vector3(1, 5.4f, 8)),
                (new Vector3(OwnerRoomMaxX + .5f, 2.4f, 18), new Vector3(1, 5.4f, 8)),
                (new Vector3(mx, 2.4f, OwnerRoomMaxZ + .5f), new Vector3(8, 5.4f, 1)),
                (new Vector3(mx, OwnerRoomHeight + .5f, 18), new Vector3(8, 1, 8))
            })
                Solid(center, start);
            Helpers.NewBoxCollider(target, new Vector3(mx, -.5f, 18.5f), new Vector3(8, 1, 8), GameConstants.World, "floor");
            all.AddRange(lights);
        }
    }
}
