using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Floor tiles, bridges, bars and pits.</summary>
    public static partial class World
    {
        /// <summary>A wall that goes down into a pit and gets lost in the dark.</summary>
        static void Sink(Transform target, Vector3 start, Vector3 end, Vector3 inn, float bot)
        {
            var side = (end - start).normalized;
            int count = wallMesh.vertices.Count;
            int number = Mathf.Max(1, Mathf.RoundToInt((end - start).magnitude));
            for (int j = 0; j <= 2; j++)
            {
                for (int i = 0; i <= number; i++)
                {
                    float y = j == 0 ? 0 : j == 1 ? bot * .35f : bot;
                    var vector = Vector3.Lerp(start, end, i / (float)number);
                    vector.y = y;
                    wallMesh.AddVertex(vector, inn, side, new Vector2((Mathf.Abs(side.x) > .5f ? vector.x : vector.z) / 2.6f, y / 2.6f),
                        y == 0 ? .5f : 0, lava ? 1 : j == 0 ? .75f : j == 1 ? .3f : 0);
                }
            }

            bool f = Vector3.Dot(Vector3.Cross(Vector3.up, side), inn) > 0;
            for (int j = 0; j < 2; j++)
            {
                for (int i = 0; i < number; i++)
                {
                    int k = count + j * (number + 1) + i;
                    if (f)
                        wallMesh.Quad(k, k + 1, k + number + 2, k + number + 1);
                    else
                        wallMesh.Quad(k, k + number + 1, k + number + 2, k + 1);
                }
            }

            Helpers.NewBoxCollider(target, (start + end) * .5f - inn * .14f - target.position + Vector3.up * (bot - 1) * .5f,
                new Vector3(Mathf.Abs(side.x) > .5f ? (end - start).magnitude : .2f, -bot - .9f, Mathf.Abs(side.x) > .5f ? .2f
                : (end - start).magnitude), GameConstants.World, "pitside");
        }

        // ---------- tiles
        /// <summary>Floor, pillars, blocks, pits, bridges and traps from the plan of the room.</summary>
        static void Tiles(Room room, SeededRandom random)
        {
            var middle = room.center;
            var lightSources = room.lights;
            int best = System.Array.IndexOf(Biome.All, biome);
            for (int x = 0; x < room.width; x++)
            {
                for (int z = 0; z < room.height; z++)
                {
                    var point = room.TilePos(x, z);
                    char letter = room.map[x, z];
                    if (letter == 'W')
                        continue;
                    if (letter == 'X')
                        Shaft(room, point);
                    if (Deep(letter))
                        DigPit(room, point, x, z);
                    else if (letter != 'X')
                        Slab(floorMesh, point + new Vector3(-1, 0, -1), 2, 2, 2, 2, true, vector => CornerShade(room, vector), 1,
                            (a, b) => (Noise(a * 3, b * 3) - .5f) * .03f);
                    bool Way(int a, int b) => !room.Stone(a, b) && (NavOf(room.map[a, b]) == 0 || room.map[a, b] == 'H');
                    switch (letter)
                    {
                        case 'C':
                            TowerBlock(room, point);
                            break;
                        case '#':
                        {
                            float roofY = RoofY(room, point);
                            if (best == 4)
                                hallMesh.Add("column", point, Quaternion.identity, new Vector3(.82f, .90f * roofY / 4.4f, .82f));
                            else
                                propMesh.Add("pillar", point, Quaternion.Euler(0, random.IntBelow(4) * 90, 0),
                                    new Vector3(1, 1.12f * roofY / 4.4f, 1));
                            Helpers.Post(room.root, point - middle, best == 4 ? .28f : .34f, roofY, "pillar");
                            break;
                        }

                        case 'B':
                            Block(point);
                            Helpers.NewBoxCollider(room.root, point - middle + Vector3.up * .58f, new Vector3(1.88f, 1.16f, 1.88f),
                                GameConstants.World, "block");
                            break;
                        case 'b':
                            Block(point, false, .5f);
                            Helpers.NewBoxCollider(room.root, point - middle + Vector3.up * .28f, new Vector3(1.88f, .56f, 1.88f),
                                GameConstants.World, "block");
                            break;
                        case 'L':
                            propMesh.Add("brazier", point, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.15f);
                            Helpers.Post(room.root, point - middle, .16f, .72f, "brazier");
                            flames.Add((point + Vector3.up * .98f, .30f, 0, biome.torch));
                            lightSources.Add(new LightSource(point + Vector3.up * 1.5f, biome.torch * 1.1f, 9));
                            break;
                        case '=':
                            Bridge(room.root, point, Way(x - 1, z) && Way(x + 1, z));
                            break;
                        case 'H':
                            Bars(room, point, Way(x - 1, z) && Way(x + 1, z));
                            break;
                        case 'y':
                        case 'Y':
                            for (int direction = 0; direction < 4; direction++)
                            {
                                if (room.Stone(x + stepX[direction], z - stepZ[direction]))
                                {
                                    var offset = new Vector3(stepX[direction], 0, stepZ[direction]);
                                    AddIvy(room.root, point + offset * .90f, Helpers.YawOf(-offset), .95f, (room.ceilingHeight - .35f) / 3);
                                }
                            }

                            break;
                        case '^':
                            propMesh.Add("spikeplate", point, Quaternion.identity, 1);
                        {
                            var target = Helpers.NewObject("spikes", room.root, AssetLoader.Mesh("spikes"),
                                AssetLoader.Char("Props")).transform;
                            target.position = point + Vector3.down * .9f;
                            target.localScale = new Vector3(1.55f, 1.1f, 1.55f);
                            room.traps.Add(new Trap { kind = '^', position = point, transform = target, timeOffset = (x + z) % 2 * 1.6f });
                        }

                            break;
                        case 'v':
                            propMesh.Add("vent", point, Quaternion.identity, 1.3f);
                            room.traps.Add(new Trap { kind = 'v', position = point, timeOffset = ((x * 3 + z * 5) % 4) * 1.0f });
                            break;
                        case 'A':
                        {
                            var target = Helpers.NewObject("axe", room.root, AssetLoader.Mesh("axetrap"),
                                AssetLoader.Char("Props")).transform;
                            float h = RoofY(room, point) - 4.4f;
                            target.position = point + Vector3.up * 4.4f;
                            target.localScale = Vector3.one * 1.17f;
                            if (h > .1f)
                                AddBeam(wallMesh, point + Vector3.up * (4.35f + h * .5f), new Vector3(.09f, h * .5f + .05f, .09f), 2.6f,
                                    vector => .8f, true, false);
                            room.traps.Add(new Trap { kind = 'A', position = point, transform = target, timeOffset = (x + z) * .9f,
                                axis = random.Chance(.5f) ? 0 : 90 });
                            break;
                        }

                        case 'o':
                            propMesh.Add("shroom_big", point, Quaternion.Euler(0, random.FloatBetween(0, 360), 0), 1.25f);
                            Glow(lightSources, point + Vector3.up * 1.1f, new Color(.55f, .35f, 1f), 4, .2f);
                            room.traps.Add(new Trap { kind = 'o', position = point });
                            Helpers.NewBoxCollider(room.root, point - middle + Vector3.up * .25f, new Vector3(.3f, .5f, .3f),
                                GameConstants.World, "stem");
                            break;
                        case 'i':
                        {
                            float h = RoofY(room, point) - .1f;
                            propMesh.Add("vine", point + Vector3.up * h, Quaternion.Euler(0, random.FloatBetween(0, 360), 0),
                                new Vector3(1.2f, 1.12f * h / 4.3f, 1.2f), 1);
                            var created = new GameObject("vine") { layer = GameConstants.Climb };
                            created.transform.SetParent(room.root, false);
                            created.transform.position = point + Vector3.up * (h + .7f) * .5f;
                            var capsuleCollider = created.AddComponent<CapsuleCollider>();
                            capsuleCollider.radius = .06f;
                            capsuleCollider.height = h - .7f;
                        }

                            break;
                    }
                }
            }

            PitFloor(room);
        }

        /// <summary>Two meters of bridge with the top at the height of the floor. A plain stone one as long as there is no model for it.</summary>
        static void Bridge(Transform target, Vector3 point, bool ew)
        {
            if (AssetLoader.Exists("bridge"))
            {
                var start = AssetLoader.Mesh("bridge").bounds.size;
                Batch("bridge").Add("bridge", point, Quaternion.Euler(0, start.x > start.z == ew ? 0 : 90, 0), 1);
            }
            else
            {
                AddBeam(wallMesh, point + Vector3.down * .13f, new Vector3(ew ? 1 : .95f, .13f, ew ? .95f : 1), 2.6f, vector => .9f);
            }

            Helpers.NewBoxCollider(target, point - target.position + Vector3.down * .15f, new Vector3(ew ? 2 : 1.9f, .3f, ew ? 1.9f : 2),
                GameConstants.World, "bridge");
        }

        /// <summary>Bars over a pit. Hold on to them and swing across.</summary>
        static void Bars(Room room, Vector3 point, bool ew)
        {
            point += Vector3.up * BarH;
            if (AssetLoader.Exists("bars"))
            {
                Batch("bars").Add("bars", point, Quaternion.Euler(0, ew ? 90 : 0, 0), Vector3.one, 1);
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = -.8f + .4f * i;
                    AddBeam(wallMesh, point + (ew ? new Vector3(a, 0, 0) : new Vector3(0, 0, a)), ew ? new Vector3(.04f, .04f, 1)
                        : new Vector3(1, .04f, .04f), 2.6f, vector => 1);
                }
            }

            Helpers.NewBoxCollider(room.root, point - room.center, new Vector3(2, .09f, 2), GameConstants.Climb, "bars");
        }

        /// <summary>The bottom of all pits of a room in one piece: hot lava, or darkness far below.</summary>
        static void PitFloor(Room room)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var ix = new List<int>();
            bool P(int a, int b) => a >= 0 && b >= 0 && a < room.width && b < room.height && Deep(room.map[a, b]);
            int count = lava ? 4 : 1;
            float y = lava ? -.42f : -3.9f;
            for (int x = 0; x < room.width; x++)
            {
                for (int z = 0; z < room.height; z++)
                {
                    if (!Deep(room.map[x, z]))
                        continue;
                    var point = room.TilePos(x, z) - room.center;
                    int s = vertices.Count;
                    for (int j = 0; j <= count; j++)
                    {
                        for (int i = 0; i <= count; i++)
                        {
                            vertices.Add(point + new Vector3(-1 + i * 2f / count, y, -1 + j * 2f / count));
                            bool e = i == 0 && !P(x - 1, z) || i == count && !P(x + 1, z) || j == 0 && !P(x, z + 1) || j == count
                                && !P(x, z - 1);
                            colors.Add(!lava ? Color.white : e ? new Color(1, 0, 0, 1) : new Color(0, 0, 0, 1));
                            if (i < count && j < count)
                            {
                                int k = s + j * (count + 1) + i;
                                ix.Add(k);
                                ix.Add(k + count + 1);
                                ix.Add(k + count + 2);
                                ix.Add(k);
                                ix.Add(k + count + 2);
                                ix.Add(k + 1);
                            }
                        }
                    }

                    if (!lava && (x + z) % 2 == 0 && room.map[x, z] == '~')
                        propMesh.Add("spikes", room.center + point + Vector3.down * 3.9f, Quaternion.identity, new Vector3(1.6f, 2, 1.6f),
                            .3f);
                }
            }

            if (vertices.Count == 0)
                return;
            var mesh = new Mesh { name = "pit" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, new Vector2[vertices.Count]);
            mesh.SetTriangles(ix, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Helpers.NewObject(lava ? "lava" : "dark", room.root, mesh, lava ? lavaM : Dark);
        }
    }
}
