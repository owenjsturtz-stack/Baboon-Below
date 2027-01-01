using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Builds the hallway with the five moderator rooms.</summary>
    public static partial class World
    {
        // ---------- the hallway behind the left aisle with five doors and five small rooms
        public const float ModX = -8.5f;
        public const float ModX1 = -1.6f;
        public const float HallwayMinX = -10.2f;
        public const float HallwayMaxX = -6.8f;
        public const float HallwayMaxZ = 24;
        public const float HallwayHeight = 4.2f;
        public const float Mr = 3.4f;
        public static Transform ModRoot { get; private set; }

        public static readonly Transform[] denRoot = new Transform[5];
        /// <summary>Room r: its corner, its size is 4.4 m. The door stands in the middle of the wall that looks to the hallway.</summary>
        public static Vector3 ModeratorRoomCorner(int row) => row == 4 ? new Vector3(-10.7f, 0, 24.4f)
            : new Vector3(row % 2 == 0 ? -15 : -6.4f, 0, row < 2 ? 14.8f : 19.6f);
        public static Vector3 DenOut(int row) => row == 4 ? Vector3.back : row % 2 == 0 ? Vector3.right : Vector3.left;
        public static Vector3 DenMid(int row) => ModeratorRoomCorner(row) + new Vector3(2.2f, 0, 2.2f);
        public static Vector3 DenDoor(int row) => DenMid(row) + DenOut(row) * 2.4f;
        public static readonly Color[] denC =
        {
            new Color(1, .36f, .30f),
            new Color(.36f, .62f, 1),
            new Color(.42f, .90f, .46f),
            new Color(.76f, .46f, 1),
            new Color(1, .66f, .26f)
        };
        static float HallwayShade(Vector3 point) => Mathf.Lerp(.58f, 1, Mathf.Clamp01(point.y / 1.2f));
        static void ModSolids(Action<Vector3, Vector3, float, string> solid)
        {
            float a = ModX - DoorW;
            float b = ModX + DoorW;
            float z = (HallFrontZ + OwnerRoomMinZ) * .5f;
            float t = OwnerRoomMinZ - HallFrontZ;
            solid(new Vector3((-13 + a) * .5f, 7, z), new Vector3(a + 13, 16, t), 0, "wall");
            solid(new Vector3((b + ModX1) * .5f, 7, z), new Vector3(ModX1 - b, 16, t), 0, "wall");
            solid(new Vector3(ModX, (DoorH + 15) * .5f, z), new Vector3(b - a + .1f, 15 - DoorH, t), 0, "wall");
        }

        /// <summary>One wall from a to b with door openings, c metres from a.</summary>
        static void Side(LitMeshBuilder mesh, Vector3 start, Vector3 end, float height, Vector3 eye, params float[] doors)
        {
            var delta = end - start;
            float length = delta.magnitude;
            float x = 0;
            delta /= length;
            foreach (float door in doors)
            {
                Rect(mesh, start + delta * x, delta * (door - DoorW - x), Vector3.up * height, eye, 2.6f, HallwayShade);
                Rect(mesh, start + delta * (door - DoorW) + Vector3.up * DoorH, delta * (2 * DoorW), Vector3.up * (height - DoorH), eye,
                    2.6f, HallwayShade);
                x = door + DoorW;
            }

            Rect(mesh, start + delta * x, delta * (length - x), Vector3.up * height, eye, 2.6f, HallwayShade);
        }

        /// <summary>The solid part of a wall, .4 m thick, a to b is its middle line.</summary>
        static void Strip(Transform target, float x0, float z0, float x1, float z1, params float[] doors)
        {
            var start = new Vector3(x0, 0, z0);
            var delta = new Vector3(x1 - x0, 0, z1 - z0);
            float length = delta.magnitude;
            float x = 0;
            delta /= length;
            void B(float s, float e, float y0)
            {
                var center = start + delta * ((s + e) * .5f) + Vector3.up * ((y0 + 5.4f) * .5f);
                Helpers.NewBoxCollider(target, center,
                    new Vector3(Mathf.Abs(delta.x) * (e - s) + Mathf.Abs(delta.z) * .4f, 5.4f - y0,
                    Mathf.Abs(delta.z) * (e - s) + Mathf.Abs(delta.x) * .4f), GameConstants.World, "wall");
            }

            foreach (float door in doors)
            {
                B(x, door - DoorW, -.4f);
                B(door - DoorW, door + DoorW, DoorH);
                x = door + DoorW;
            }

            B(x, length, -.4f);
        }

        static void Ground(Transform transform, string name, float x0, float z0, float x1, float z1, float y, Material material,
            List<LightSource> lights)
        {
            var litMeshBuilder = new LitMeshBuilder();
            Rect(litMeshBuilder, new Vector3(x0, y, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), Vector3.up * 50, 2.8f,
                point => .92f, .62f);
            for (int i = 0; i < litMeshBuilder.tangents.Count; i++)
                litMeshBuilder.tangents[i] = new Vector4(1, 0, 0, -1);
            AddMeshObject(transform, name, litMeshBuilder, material, lights, noOcc, Vector3.zero);
        }

        static void Roof(Transform transform, float x0, float z0, float x1, float z1, float height, List<LightSource> lights)
        {
            var litMeshBuilder = new LitMeshBuilder();
            Rect(litMeshBuilder, new Vector3(x0, height, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0),
                new Vector3((x0 + x1) * .5f, 0, (z0 + z1) * .5f), 2.4f, point => .9f);
            AddMeshObject(transform, "ceiling", litMeshBuilder, vaultM, lights, noOcc, Vector3.zero);
        }

        static Material Dyed(Color color)
        {
            var material = Tile("snow", Color.white);
            material.SetColor(ShaderIds.Tint, color);
            return material;
        }

        /// <summary>Builds hallway and rooms. Every part has its own lamps, so nothing shines through the walls.</summary>
        static void ModHalls(Transform target, List<LightSource> all)
        {
            var o = ModRoot = new GameObject("Moderator hallway").transform;
            o.SetParent(target, false);
            var stone = Tile("hall_wall", Color.white);
            stone.SetColor(ShaderIds.Tint, new Color(.66f, .74f, .92f));
            var floor = Tile("hall_floor", Color.white);
            var lights = new List<LightSource>();
            var eye = new Vector3(ModX, 1.8f, 19.2f);
            foreach (float z in new[] { 16.2f, 19.4f, 22.6f })
                lights.Add(new LightSource(new Vector3(ModX, 3.1f, z), new Color(1.15f, 1.0f, .82f), 6));
            for (int r = 0; r < 5; r++)
                lights.Add(new LightSource(DenDoor(r) + DenOut(r) * .75f + Vector3.up * 2.5f, denC[r] * .8f, 2.6f));
            var litMeshBuilder = new LitMeshBuilder();
            Side(litMeshBuilder, new Vector3(HallwayMinX, 0, OwnerRoomMinZ), new Vector3(HallwayMinX, 0, HallwayMaxZ), HallwayHeight, eye,
                2.6f, 7.4f);
            Side(litMeshBuilder, new Vector3(HallwayMaxX, 0, OwnerRoomMinZ), new Vector3(HallwayMaxX, 0, HallwayMaxZ), HallwayHeight, eye,
                2.6f, 7.4f);
            Side(litMeshBuilder, new Vector3(HallwayMinX, 0, HallwayMaxZ), new Vector3(HallwayMaxX, 0, HallwayMaxZ), HallwayHeight, eye,
                1.7f);
            Side(litMeshBuilder, new Vector3(HallwayMinX, 0, OwnerRoomMinZ), new Vector3(HallwayMaxX, 0, OwnerRoomMinZ), HallwayHeight, eye,
                1.7f);
            for (int r = 0; r < 5; r++)
            {
                var denOut = DenOut(r);
                var other = Vector3.Cross(Vector3.up, -denOut);
                var delta = DenDoor(r) + denOut * .2f;
                foreach (int s in new[] { -1, 1 })
                    Rect(litMeshBuilder, delta + other * (s * DoorW), denOut * -.4f, Vector3.up * DoorH, DenDoor(r) + Vector3.up, 1.3f,
                        HallwayShade);
                Rect(litMeshBuilder, delta - other * DoorW + Vector3.up * DoorH, other * (2 * DoorW), denOut * -.4f, DenDoor(r), 1.3f,
                    point => .8f);
            }

            AddMeshObject(o, "stone", litMeshBuilder, stone, lights, noOcc, Vector3.zero);
            Ground(o, "floor", HallwayMinX - .4f, HallFrontZ, HallwayMaxX + .4f, HallwayMaxZ + .4f, 0, floor, lights);
            Ground(o, "runner", ModX - .75f, HallFrontZ + .02f, ModX + .75f, HallwayMaxZ + .3f, .014f, Dyed(new Color(.16f, .24f, .52f)),
                lights);
            Roof(o, HallwayMinX, OwnerRoomMinZ, HallwayMaxX, HallwayMaxZ, HallwayHeight, lights);
            all.AddRange(lights);
            for (int r = 0; r < 5; r++)
            {
                var center = ModeratorRoomCorner(r);
                var middle = DenMid(r);
                var denOut = DenOut(r);
                var k = denRoot[r] = new GameObject("Room " + (r + 1)).transform;
                k.SetParent(target, false);
                var lightSources = new List<LightSource>
                {
                    new LightSource(middle + Vector3.up * 2.3f, Color.Lerp(new Color(1.3f, 1.1f, .85f), denC[r] * 1.3f, .35f), 5)
                };
                var e = middle + Vector3.up * 1.6f;
                Vector3 c0 = center;
                Vector3 c1 = center + Vector3.right * 4.4f;
                Vector3 c2 = center + Vector3.forward * 4.4f;
                Vector3 c3 = center + new Vector3(4.4f, 0, 4.4f);
                var no = new float[0];
                var yes = new[] { 2.2f };
                var v = new LitMeshBuilder();
                Side(v, c0, c2, Mr, e, denOut.x < 0 ? yes : no);
                Side(v, c1, c3, Mr, e, denOut.x > 0 ? yes : no);
                Side(v, c0, c1, Mr, e, denOut.z < 0 ? yes : no);
                Side(v, c2, c3, Mr, e, no);
                AddMeshObject(k, "stone", v, stone, lightSources, noOcc, Vector3.zero);
                Ground(k, "floor", center.x, center.z, c3.x, c3.z, 0, floor, lightSources);
                Ground(k, "carpet", middle.x - 1.45f, middle.z - 1.45f, middle.x + 1.45f, middle.z + 1.45f, .014f, Dyed(denC[r] * .55f),
                    lightSources);
                Roof(k, center.x, center.z, c3.x, c3.z, Mr, lightSources);
                all.AddRange(lightSources);
                k.gameObject.SetActive(false);
            }

            o.gameObject.SetActive(false);
            Strip(target, -10.4f, 14.4f, -10.4f, 24.4f, 2.6f, 7.4f);
            Strip(target, -6.6f, 14.4f, -6.6f, 24.4f, 2.6f, 7.4f);
            Strip(target, -15.4f, 24.2f, -1.6f, 24.2f, 6.9f);
            foreach (float x in new[] { -15.2f, -1.8f })
                Strip(target, x, 14.4f, x, 24.4f);
            foreach (float z in new[] { 14.6f, 19.4f })
            {
                Strip(target, -15, z, -10.6f, z);
                Strip(target, -6.4f, z, -2, z);
            }

            Strip(target, -10.9f, 24.4f, -10.9f, 29.2f);
            Strip(target, -6.1f, 24.4f, -6.1f, 29.2f);
            Strip(target, -11.1f, 29, -5.9f, 29);
            foreach (var(x, z, sx, sz, height)in new[]
            {
                (ModX, 19.2f, 4f, 10.4f, HallwayHeight),
                (-12.8f, 19.4f, 5f, 10.4f, Mr),
                (-4.2f, 19.4f, 5f, 10.4f, Mr),
                (ModX, 26.6f, 5.2f, 5f, Mr)
            })
                Helpers.NewBoxCollider(target, new Vector3(x, height + .5f, z), new Vector3(sx, 1, sz), GameConstants.World, "roof");
            Helpers.NewBoxCollider(target, new Vector3(ModX, -.5f, 21.5f), new Vector3(14.4f, 1, 15.4f), GameConstants.World, "floor");
        }
    }
}
