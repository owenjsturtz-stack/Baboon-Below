using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Builds the walls, torches and props of a room.</summary>
    public static partial class World
    {
        static float Noise(float x, float z) => Mathf.PerlinNoise(x * .31f + 40.3f, z * .31f + 17.7f);
        static Vector3 Wobble(Vector3 point)
        {
            float a = Mathf.PerlinNoise(point.x * .9f + point.y * .7f, point.z * .9f + 9) - .5f;
            float b = Mathf.PerlinNoise(point.z * .8f + point.y * .6f + 31, point.x * .8f) - .5f;
            return new Vector3(a, 0, b) * .10f;
        }

        static float CornerShade(Room room, Vector3 point)
        {
            float a = Mathf.Lerp(.50f, 1, Mathf.Clamp01(room.ToWall(point) / 1.3f));
            foreach (var shadeSpot in room.shadeSpots)
            {
                float length = new Vector2(point.x - shadeSpot.x, point.z - shadeSpot.y).magnitude;
                if (point.y < shadeSpot.w - .1f)
                    a *= Mathf.Lerp(.55f, 1, Mathf.Clamp01((length - shadeSpot.z * .8f) / .8f));
            }

            return a;
        }

        /// <summary>The way down: a deep square shaft. Boss rooms keep it closed with a piece of floor until the boss is beaten.</summary>
        static void Shaft(Room room, Vector3 point)
        {
            room.exit = point;
            for (int direction = 0; direction < 4; direction++)
            {
                var offset = new Vector3(stepX[direction], 0, stepZ[direction]);
                var side = Vector3.Cross(Vector3.up, offset);
                int count = wallMesh.vertices.Count;
                for (int j = 0; j <= 6; j++)
                {
                    for (int i = 0; i <= 2; i++)
                    {
                        float progress = j / 6f;
                        float y = -9 * progress * Mathf.Lerp(.5f, 1, progress);
                        var vector = point + offset + side * (i - 1);
                        vector.y = y;
                        wallMesh.AddVertex(vector, -offset, side, new Vector2((side.x != 0 ? vector.x : vector.z) / 2.6f, y / 2.6f), 0,
                            Mathf.Lerp(.8f, .12f, Mathf.Sqrt(progress)));
                    }
                }

                for (int j = 0; j < 6; j++)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        int k = count + j * 3 + i;
                        wallMesh.Quad(k, k + 1, k + 4, k + 3);
                    }
                }
            }

            var created = Helpers.NewObject("dark", room.root, MeshShapes.Disc, Dark);
            created.transform.position = point + Vector3.down * 8.8f;
            created.transform.localScale = new Vector3(3, 1, 3);
            Glow(room.lights, point + Vector3.down * 4.2f, biome.accent * 1.3f, 4.5f, .9f);
            if (room.type != RoomType.Boss)
                return;
            HallSlab(decorMesh2, point + new Vector3(-1, 0, -1), 2, 2, true, true, vector => CornerShade(room, vector));
            room.plug = Helpers.NewObject("plug", room.root, decorMesh2.Bake("plug", biome, room.lights, room.shadeSpots, room.center),
                floorM);
            decorMesh2.Clear();
        }

        static bool NearCell(Room room, Vector3 point)
        {
            for (int i = 0; i < 4; i++)
            {
                if (room.WalkCode(point + new Vector3((i & 1) == 0 ? -.3f : .3f, 0, (i & 2) == 0 ? -.3f : .3f)) != 0)
                    return true;
            }

            return room.exit != Vector3.zero && (point - room.exit).Flat().magnitude < 2.1f;
        }

        /// <summary>A big stone block you can climb: stone sides, a ledge and a flat top.</summary>
        static void Block(Vector3 center, bool camp = false, float tall = 1)
        {
            if (!camp)
            {
                if (biome.cut.isRock)
                    RockBlock(center, tall);
                else
                    StoneBlock(center, tall);
                return;
            }

            int count = bprof.Length;
            for (int direction = 0; direction < 4; direction++)
            {
                var offset = new Vector3(stepX[direction], 0, stepZ[direction]);
                var side = Vector3.Cross(Vector3.up, offset);
                int s = wallMesh.vertices.Count;
                for (int j = 0; j < count; j++)
                {
                    for (int i = 0; i <= 4; i++)
                    {
                        float width = bprof[j].y;
                        float t = i / 2f - 1;
                        var point = center + offset * width + side * (width * t);
                        point.y = center.y + bprof[j].x * tall;
                        int a = Mathf.Max(0, j - 1);
                        int b = Mathf.Min(count - 1, j + 1);
                        var normal = (offset * (bprof[b].x - bprof[a].x) - Vector3.up * (bprof[b].y - bprof[a].y)).normalized;
                        if (Mathf.Abs(t) > .9f)
                            normal = (normal + side * (t * .35f)).normalized;
                        float wx = direction % 2 == 0 ? point.x : point.z;
                        wallMesh.AddVertex(point, normal, side,
                            new Vector2((direction == 0 || direction == 3 ? 1 : -1) * wx / 2.1f + .13f * direction, point.y / 2.1f + .07f),
                            Mathf.Clamp01((Noise(point.x * 1.7f, point.z * 1.7f + point.y) - .38f) * 1.3f + (j == 0 ? .3f : 0)),
                            Mathf.Lerp(.5f, 1, Mathf.Clamp01(point.y / .7f)) * (j == 3 || j == 4 ? .9f : 1));
                    }
                }

                for (int j = 0; j < count - 1; j++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int k = s + j * 5 + i;
                        wallMesh.Quad(k, k + 1, k + 6, k + 5);
                    }
                }
            }

            Slab(camp ? wallMesh : floorMesh, center + new Vector3(-.93f, 1.2f * tall, -.93f), 1.86f, 1.86f, 2, 2, true, vector => 1,
                camp ? 1.4f : 1);
        }

        static void Slab(LitMeshBuilder mesh, Vector3 offset, float width, float height, int nx, int nz, bool up,
            System.Func<Vector3, float> ao, float laym, System.Func<float, float, float> yf = null)
        {
            int count = mesh.vertices.Count;
            for (int z = 0; z <= nz; z++)
            {
                for (int x = 0; x <= nx; x++)
                {
                    var point = offset + new Vector3(width * x / nx, 0, height * z / nz);
                    if (yf != null)
                        point.y += yf(point.x, point.z);
                    float length = Mathf.Clamp01((Noise(point.x, point.z) - .40f) * 1.9f) * laym;
                    float a = ao(point);
                    mesh.AddVertex(point, up ? Vector3.up : Vector3.down, Vector3.right, new Vector2(point.x, point.z) / 2.8f,
                        Mathf.Clamp01(length + (1 - a) * .3f * laym), a);
                    if (up)
                        mesh.tangents[mesh.tangents.Count - 1] = new Vector4(1, 0, 0, -1);
                }
            }

            for (int z = 0; z < nz; z++)
            {
                for (int x = 0; x < nx; x++)
                {
                    int k = count + z * (nx + 1) + x;
                    if (up)
                        mesh.Quad(k, k + nx + 1, k + nx + 2, k + 1);
                    else
                        mesh.Quad(k, k + 1, k + nx + 2, k + nx + 1);
                }
            }
        }

        static void AddMeshObject(Transform target, string name, LitMeshBuilder mesh, Material material, List<LightSource> lights,
            List<Vector4> occ, Vector3 offset)
        {
            if (mesh.vertices.Count == 0)
                return;
            var created = Helpers.NewObject(name, target, mesh.Bake(name, biome, lights, occ, offset), material);
            mesh.Clear();
        }

        static void Flames(Transform target, Vector3 offset)
        {
            if (flames.Count == 0)
                return;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var k = new List<Vector4>();
            var colors = new List<Color>();
            var ix = new List<int>();
            float ph = 0;
            foreach (var flame in flames)
            {
                ph += .37f;
                for (int q = 0; q < 2; q++)
                {
                    bool halo = q == 1;
                    if (flame.kind > .5f && !halo)
                        continue;
                    int count = vertices.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        vertices.Add(flame.p - offset);
                        uv.Add(new Vector2(i == 0 || i == 3 ? -1 : 1, i < 2 ? -1 : 1));
                        k.Add(new Vector4(halo ? flame.s * 5.2f : flame.s, halo ? 1 : 0, ph, 0));
                        colors.Add(halo ? flame.c.Brighter(.55f) : flame.c);
                    }

                    ix.AddRange(new[] { count, count + 1, count + 2, count, count + 2, count + 3 });
                }
            }

            var mesh = new Mesh { name = "flames" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, k);
            mesh.SetColors(colors);
            mesh.SetTriangles(ix, 0);
            mesh.RecalculateBounds();
            var b = mesh.bounds;
            b.Expand(3);
            mesh.bounds = b;
            Helpers.NewObject("flames", target, mesh, flameM);
            flames.Clear();
        }

        static void Torch(List<LightSource> lights, Vector3 point, Vector3 inn, float s = 1)
        {
            if (biome.cut != null && biome.cut.isRock)
            {
                MineLamp(lights, point, inn, s);
                return;
            }

            propMesh.Add("torch", point, Quaternion.LookRotation(inn), 1.35f * s, 1);
            var forward = point + inn * .32f * s + Vector3.up * .30f * s;
            flames.Add((forward, .17f * s, 0, biome.torch));
            lights.Add(new LightSource(forward + inn * .25f + Vector3.up * .15f, biome.torch, 9.5f));
        }

        static void BuildRoom(Room room)
        {
            var random = new SeededRandom(room.seed + 77);
            room.root = new GameObject("Room " + room.id + " " + room.type).transform;
            room.root.SetParent(root, false);
            room.root.position = room.center;
            var lightSources = room.lights;
            lightSources.Clear();
            var middle = room.center;
            Edges(room);
            if (room.type == RoomType.Start)
                CampPlace(room);
            DressWalls(room, random);
            Tiles(room, random);
            Shell(room, random);
            DressRoof(room, random);
            FloorBoxes(room);
            if (room.holes.Count > 0 && lava)
                Glow(lightSources, middle + Vector3.up * .3f, new Color(1.0f, .35f, .08f), 7, 0);
            if (lava)
            {
                foreach (var hole in room.holes)
                    lightSources.Add(new LightSource(hole + Vector3.up * .1f, new Color(1.0f, .36f, .08f), 4.2f));
            }

            Breakables(room, random);
            Clutter(room, new SeededRandom(room.seed + 5511));
            SetPieces(room);
            room.altar = middle;
            LightBreakables(room);
            LitMeshBuilder.sun = OpenToSky(room) ? new Color(.17f, .29f, .34f) : Color.black;
            LitMeshBuilder.sunDir = moonDirection.normalized;
            Skin(room.root, wallMesh, middle);
            AddMeshObject(room.root, "walls", wallMesh, wallM, lightSources, room.shadeSpots, middle);
            {
                var roomFloor = RoomFloor(room);
                AddMeshObject(room.root, "floor", floorMesh, roomFloor, lightSources, room.shadeSpots, middle);
                if (room.plug)
                    room.plug.GetComponent<MeshRenderer>().sharedMaterial = roomFloor;
            }

            AddMeshObject(room.root, "props", propMesh, propM, lightSources, noOcc, middle);
            AddMeshObject(room.root, "hall", hallMesh, hallM, lightSources, noOcc, middle);
            AddMeshObject(room.root, "ruins", ruinMesh, ruinM, lightSources, noOcc, middle);
            AddMeshObject(room.root, "camp", campMesh, campM, lightSources, noOcc, middle);
            AddMeshObject(room.root, "things on show", showMesh, showM, lightSources, noOcc, middle);
            LitMeshBuilder.sun = Color.black;
            AddMeshObject(room.root, "decor", decorMesh, decorM, lightSources, noOcc, middle);
            Flames(room.root, middle);
            for (int i = 0; i < room.walkable.Length; i++)
            {
                if (room.walkable[i] == 0)
                {
                    var point = room.CellPos(i);
                    if (room.ToWall(point) > 1.4f)
                        room.spots.Add(point);
                }
            }
        }

        static void Glow(List<LightSource> lights, Vector3 point, Color color, float range, float halo)
        {
            lights.Add(new LightSource(point, color, range));
            if (halo > 0)
                flames.Add((point, halo, 1, color.Brighter(.6f)));
        }

        static void Breakable(Room room, Vector3 point, string kind, float yaw)
        {
            var created = Helpers.NewObject(kind, room.root, AssetLoader.Mesh(kind), AssetLoader.Char("Props"));
            created.transform.position = point;
            float s = kind == "pot" ? 1.15f : 1;
            created.transform.rotation = Quaternion.Euler(0, yaw, 0);
            created.transform.localScale = Vector3.one * s;
            var box = Helpers.NewBoxCollider(created.transform, new Vector3(0, kind == "pot" ? .24f : kind == "crate" ? .31f : .385f, 0),
                kind == "pot" ? new Vector3(.36f, .48f, .36f) : kind == "crate" ? new Vector3(.61f, .62f, .61f)
                : new Vector3(.60f, .77f, .60f), GameConstants.World);
            room.breakables.Add(new Breakable { transform = created.transform, position = point, radius = kind == "pot" ? .22f : .34f,
                height = kind == "pot" ? .48f : .75f, kind = kind, collider = box });
        }

        static void AddWallCollider(Room room, Vector3 start, Vector3 end, Vector3 offset, float y0, float y1, float th)
        {
            var middle = (start + end) * .5f + offset * (th * .5f);
            float length = (end - start).magnitude;
            if (length < .05f)
                return;
            bool x = Mathf.Abs(offset.z) > .5f;
            Helpers.NewBoxCollider(room.root, new Vector3(middle.x, (y0 + y1) * .5f, middle.z) - room.root.position,
                new Vector3(x ? length : th, y1 - y0, x ? th : length), GameConstants.World, "wall");
        }

    }
}
