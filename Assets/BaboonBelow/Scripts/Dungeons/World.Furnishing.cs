using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The hand-made things of the worlds: beams, posts, lamps, rails, and the big pieces that tell a story.</summary>
    public static partial class World
    {
        const float BelowRoof = .38f;
        static readonly LitMeshBuilder ruinMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder campMesh = new LitMeshBuilder();
        static Material ruinM, campM;
        static bool bigPiece;

        // ---------- under the roof
        /// <summary>A long beam out of pieces, so that the grain of the wood never gets stretched.</summary>
        static void LongBeam(Vector3 middle, float length)
        {
            int pieces = Mathf.Max(1, Mathf.RoundToInt(length / 4));
            float piece = length / pieces;
            for (int i = 0; i < pieces; i++)
                ruinMesh.Add("beam_old", middle + Vector3.right * (piece * (i + .5f) - length * .5f), Quaternion.Euler(0, i % 2 * 180, 0),
                    new Vector3(piece / 4, 1, 1), 1);
        }

        /// <summary>Three beams carry the roof. They lie on brackets, or on posts in the mine.</summary>
        static void RoofBeams(Room room)
        {
            for (int i = -1; i <= 1; i++)
            {
                float z = i * room.HalfHeight * .55f;
                if (i == 0 && (room.link[1] >= 0 || room.link[3] >= 0))
                    z = Dice(room.seed, 77) < .5f ? 1.7f : -1.7f;
                float high = room.ceilingHeight - BelowRoof;
                LongBeam(room.center + new Vector3(0, high, z), room.HalfWidth * 2);
                int row = Mathf.Clamp((int)((room.HalfHeight - z) * .5f), 0, room.height - 1);
                for (int s = -1; s <= 1; s += 2)
                {
                    bool door = Mathf.Abs(z) < 2.4f && room.link[s > 0 ? 1 : 3] >= 0;
                    if (door || room.map[s > 0 ? room.width - 1 : 0, row] == 'W')
                        continue;
                    var wall = room.center + new Vector3(s * room.HalfWidth, 0, z);
                    if (biome.cut.isRock)
                        ruinMesh.Add("mine_post", wall + Vector3.left * (s * .34f), Quaternion.Euler(0, i * 90, 0), new Vector3(1, high / 4.4f, 1));
                    else
                        ruinMesh.Add("brace", wall + Vector3.up * (high - .155f), Quaternion.LookRotation(Vector3.left * s), 1, 1);
                }
            }
        }

        // ---------- at the walls
        /// <summary>A miner's lamp on a wooden arm.</summary>
        static void MineLamp(List<LightSource> lights, Vector3 point, Vector3 inn, float s)
        {
            point += inn * .20f + Vector3.up * .55f;
            ruinMesh.Add("mine_lamp", point, Quaternion.LookRotation(inn), 1.15f * s, 1);
            Glow(lights, point + inn * (.60f * s) + Vector3.down * (.13f * s), biome.torch, 9.5f, .17f);
        }

        /// <summary>Something that leans against the wall.</summary>
        static void Lean(string mesh, Vector3 foot, Vector3 inn, float away, float tilt) =>
            ruinMesh.Add(mesh, foot + inn * away, Quaternion.LookRotation(inn) * Quaternion.Euler(-17, 0, tilt), 1.1f);

        /// <summary>One thing for a piece of wall in the crypt. Which one is a number from 0 to 1.</summary>
        static void CryptWall(List<LightSource> lights, SeededRandom random, Vector3 foot, Vector3 inn, Quaternion rotation, float which)
        {
            var any = Quaternion.Euler(0, random.FloatBetween(0, 360), 0);
            if (which < .20f)
            {
                propMesh.Add("banner", foot + inn * .06f + Vector3.up * 3.35f, rotation, 1.05f, 1);
            }
            else if (which < .32f)
            {
                propMesh.Add("root", foot + inn * .12f + Vector3.up * 3.6f, rotation, 1.25f, 1);
            }
            else if (which < .40f)
            {
                ruinMesh.Add("chain_heavy", foot + inn * .25f + Vector3.up * 2.3f, rotation, 1, 1);
            }
            else if (which < .54f)
            {
                ruinMesh.Add("coffin", foot + inn * .72f, rotation * Quaternion.Euler(0, random.FloatBetween(-3, 3), 0), .92f);
            }
            else if (which < .62f)
            {
                propMesh.Add("skulls", foot + inn * .55f, rotation * Quaternion.Euler(0, random.FloatBetween(-20, 20), 0), 1.05f);
            }
            else if (which < .74f)
            {
                ruinMesh.Add("candles_wax", foot + inn * .42f, any, 1.25f);
                Glow(lights, foot + inn * .55f + Vector3.up * .42f, biome.torch * .55f, 3.6f, .09f);
            }
            else if (which < .80f)
            {
                propMesh.Add("shroom_small", foot + inn * .45f, any, 1.4f);
                Glow(lights, foot + inn * .5f + Vector3.up * .35f, new Color(.16f, .46f, .48f), 2.6f, .06f);
            }
            else if (which < .88f)
            {
                propMesh.Add("fern", foot + inn * .5f, any, 1.1f);
            }
            else if (which < .95f)
            {
                propMesh.Add("rock_b", foot + inn * .5f, any, 1.05f);
            }
        }

        static void ForgeWall(SeededRandom random, Vector3 foot, Vector3 inn, Quaternion rotation, float which)
        {
            var any = Quaternion.Euler(0, random.FloatBetween(0, 360), 0);
            if (which < .16f && !bigPiece)
            {
                bigPiece = true;
                ruinMesh.Add("hammer_giant", foot + inn * .78f, rotation * Quaternion.Euler(0, random.FloatBetween(-8, 8), 0), .93f);
            }
            else if (which < .28f)
            {
                propMesh.Add("gear", foot + inn * .08f + Vector3.up * random.FloatBetween(1.7f, 2.4f),
                    rotation * Quaternion.Euler(0, 0, random.FloatBetween(0, 90)), 1.05f, 1);
            }
            else if (which < .46f)
            {
                var side = Vector3.Cross(Vector3.up, inn) * .34f;
                ruinMesh.Add("chain_heavy", foot + side + inn * .24f + Vector3.up * 2.4f, rotation, 1, 1);
                ruinMesh.Add("chain_heavy", foot - side + inn * .30f + Vector3.up * random.FloatBetween(2.5f, 3.0f), any, .9f, 1);
            }
            else if (which < .58f)
            {
                ruinMesh.Add("anvil_old", foot + inn * .75f, rotation * Quaternion.Euler(0, random.FloatBetween(-50, 50), 0), 1.05f);
            }
            else if (which < .72f)
            {
                ruinMesh.Add("coal_heap", foot + inn * .62f, any, random.FloatBetween(.9f, 1.25f));
                if (random.Chance(.6f))
                    Lean("shovel", foot + Vector3.Cross(Vector3.up, inn) * .75f, inn, .34f, random.FloatBetween(-8, 8));
            }
            else if (which < .80f)
            {
                propMesh.Add("basalt", foot + inn * .55f, any, 1.05f);
            }
            else if (which < .90f)
            {
                propMesh.Add("banner", foot + inn * .06f + Vector3.up * 3.35f, rotation, 1.05f, 1);
            }
        }

        static void MineWall(List<LightSource> lights, SeededRandom random, Vector3 foot, Vector3 inn, Quaternion rotation, float which)
        {
            var any = Quaternion.Euler(0, random.FloatBetween(0, 360), 0);
            var side = Vector3.Cross(Vector3.up, inn);
            if (which < .25f)
            {
                propMesh.Add("crystal_big", foot + inn * .62f, any, random.FloatBetween(.85f, 1.2f));
                Glow(lights, foot + inn * .85f + Vector3.up * .9f, new Color(.30f, .74f, 1.0f), 5, .18f);
            }
            else if (which < .40f)
            {
                propMesh.Add("crystal_small", foot + inn * .52f, any, 1.4f);
                Glow(lights, foot + inn * .6f + Vector3.up * .4f, new Color(.40f, .48f, 1f), 3.2f, .10f);
            }
            else if (which < .52f)
            {
                ruinMesh.Add("coal_heap", foot + inn * .72f, any, random.FloatBetween(.8f, 1.2f));
                Lean("pick", foot + side * .7f, inn, .52f, random.FloatBetween(-10, 10));
            }
            else if (which < .64f && !bigPiece)
            {
                bigPiece = true;
                var track = foot + inn * 1.0f;
                var way = Quaternion.LookRotation(side);
                ruinMesh.Add("rail", track + Vector3.down * .055f, way, 1);
                ruinMesh.Add("cart", track + Vector3.up * .05f, way * Quaternion.Euler(0, random.Chance(.5f) ? 180 : 0, 0), .96f);
            }
            else if (which < .76f)
            {
                ruinMesh.Add("sack", foot + inn * .62f - side * .24f, any, 1.05f);
                ruinMesh.Add("sack", foot + inn * .74f + side * .26f, any * Quaternion.Euler(0, 130, 0), .88f);
                Lean("shovel", foot + side * .8f, inn, .52f, random.FloatBetween(-8, 8));
            }
            else if (which < .88f)
            {
                ruinMesh.Add("boulder", foot + inn * .72f, any, random.FloatBetween(.9f, 1.25f));
            }
            else if (which < .96f)
            {
                propMesh.Add("stalactite", foot + inn * .5f + Vector3.up * 4.3f, any, 1.2f, 1);
            }
        }

        // ---------- on the floor
        /// <summary>Rails run through some of the corridors of the mine, and a bit into the rooms.</summary>
        static bool HasRails(Corridor corridor) => biome.cut.isRock && !corridor.secret && Dice(links.IndexOf(corridor), DungeonRun.floor, 91) < .62f;

        static void CorridorRails(Corridor corridor, Vector3 startPoint, Vector3 offset)
        {
            if (!HasRails(corridor))
                return;
            var way = Quaternion.LookRotation(offset);
            foreach (var part in corridor.parts)
            {
                if (part.pit)
                    continue;
                int pieces = Mathf.Max(1, Mathf.RoundToInt((part.end - part.start) / 2));
                float piece = (part.end - part.start) / pieces;
                for (int i = 0; i < pieces; i++)
                    ruinMesh.Add("rail", startPoint + offset * (part.start + piece * (i + .5f)) + Vector3.down * .055f, way,
                        new Vector3(1, 1, piece / 2));
            }
        }

        static void RoomRails(Room room)
        {
            foreach (var corridor in room.links)
            {
                if (!HasRails(corridor))
                    continue;
                var toward = new Vector3(stepX[corridor.direction], 0, stepZ[corridor.direction]) * (room == corridor.roomA ? 1 : -1);
                float half = Mathf.Abs(toward.x) > .5f ? room.HalfWidth : room.HalfHeight;
                for (float away = half - 1; away > 2.6f; away -= 2)
                {
                    var point = room.center + toward * away;
                    if (room.WalkCode(point) != 0 || room.traps.Exists(trap => (trap.position - point).Flat().sqrMagnitude < 2.6f))
                        break;
                    ruinMesh.Add("rail", point + Vector3.down * .055f, Quaternion.LookRotation(toward), 1);
                }
            }
        }

        /// <summary>A stone gutter with lava along the walls of the forge. The only bright thing in the room.</summary>
        static void LavaGutters(Room room)
        {
            const float Near = .50f;
            const float Far = .70f;
            const float High = .25f;
            int made = 0;
            for (int direction = 0; direction < 4 && made < 2; direction++)
            {
                if (room.link[direction] >= 0 || Dice(room.id, direction, 17) < .35f)
                    continue;
                var inn = new Vector3(-stepX[direction], 0, -stepZ[direction]);
                var right = Vector3.Cross(Vector3.up, inn);
                float half = (direction % 2 == 0 ? room.HalfWidth : room.HalfHeight) - .55f;
                var middle = room.center - inn * (direction % 2 == 0 ? room.HalfHeight : room.HalfWidth);
                if (!GutterFits(room, middle + inn, right, half))
                    continue;
                made++;
                int number = PlaceNumber(middle);
                for (float x = -half; x < half - .05f;)
                {
                    float next = Mathf.Min(half, x + Mathf.Lerp(.55f, .95f, Dice(number, Mathf.RoundToInt(x * 10))));
                    if (half - next < .3f)
                        next = half;
                    Vector3 At(float along, float y, float out_) => middle + right * along + Vector3.up * y + inn * out_;
                    int stone = number + Mathf.RoundToInt(x * 31);
                    float top = High - Dice(stone, 3) * .03f;
                    Stone(wallMesh, At(x + .006f, 0, Far), At(next - .006f, 0, Far), At(next - .006f, top, Far), At(x + .006f, top, Far), inn, .1f, stone, 0,
                        point => .85f);
                    Stone(wallMesh, At(x + .006f, top, Far), At(next - .006f, top, Far), At(next - .006f, top, Near), At(x + .006f, top, Near), Vector3.up, .12f,
                        stone, 0, point => 1);
                    x = next;
                }

                LavaStrip(room, middle + Vector3.up * .15f, right * half, inn * Near);
                for (float x = -half + 1.2f; x < half; x += 2.6f)
                    room.lights.Add(new LightSource(middle + right * x + inn * .35f + Vector3.up * .45f, new Color(1.25f, .40f, .09f), 4.4f));
            }
        }

        static bool GutterFits(Room room, Vector3 row, Vector3 right, float half)
        {
            for (float x = -half; x <= half; x += .5f)
            {
                if (room.WalkCode(row + right * x) != 0)
                    return false;
            }

            return true;
        }

        /// <summary>A strip of glowing lava, darker where it touches the stone.</summary>
        static void LavaStrip(Room room, Vector3 middle, Vector3 half, Vector3 wide)
        {
            var mesh = new Mesh { name = "gutter" };
            mesh.vertices = new[] { middle - half, middle + half, middle + half + wide * .5f, middle - half + wide * .5f, middle + half + wide, middle - half + wide };
            var hot = new Color(0, 0, 0, 1);
            var rim = new Color(1, 0, 0, 1);
            mesh.colors = new[] { rim, rim, hot, hot, rim, rim };
            bool turn = Vector3.Cross(half, wide).y < 0;
            mesh.triangles = turn ? new[] { 0, 2, 1, 0, 3, 2, 3, 4, 2, 3, 5, 4 } : new[] { 0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5 };
            mesh.RecalculateBounds();
            Helpers.NewObject("lava", room.root, mesh, lavaM).transform.position = Vector3.zero;
        }

        /// <summary>A small fire on the floor of the first room, so that a run starts somewhere friendly.</summary>
        static void Campfire(Room room, Vector3 point)
        {
            ruinMesh.Add("fire_ring", point, Quaternion.identity, 1.1f);
            flames.Add((point + Vector3.up * .16f, .27f, 0, biome.torch));
            room.lights.Add(new LightSource(point + Vector3.up * .75f, biome.torch * 1.25f, 8));
        }

        /// <summary>A hole in the roof where the moon looks in.</summary>
        static void MoonHole(Room room, Vector3 point)
        {
            var moon = new Color(.52f, .74f, 1.15f);
            float y = RoofY(room, point) - .035f;
            var hole = new Vector3(point.x, y, point.z);
            var night = Helpers.NewObject("night", room.root, MeshShapes.Disc, NightSky);
            night.transform.SetPositionAndRotation(hole, Quaternion.Euler(180, 20, 0));
            night.transform.localScale = new Vector3(1.5f, 1, 1.25f);
            for (int i = 0; i < 11; i++)
            {
                float angle = i / 11f * Mathf.PI * 2;
                var rim = hole + new Vector3(Mathf.Cos(angle) * .86f, .03f, Mathf.Sin(angle) * .74f);
                propMesh.Add(i % 3 == 0 ? "rock_c" : "rock_b", rim, Quaternion.Euler(i * 67, i * 131, i * 43), i % 3 == 0 ? .95f : .46f, 1);
            }

            for (int i = 0; i < 4; i++)
                propMesh.Add("root", hole + new Vector3(Mathf.Cos(i * 1.7f) * .62f, .1f, Mathf.Sin(i * 1.7f) * .5f), Quaternion.Euler(0, i * 97, 0), .55f + i * .12f, 1);
            room.lights.Add(new LightSource(new Vector3(point.x, y - .5f, point.z), moon * 1.5f, 7.5f));
            room.lights.Add(new LightSource(new Vector3(point.x, 1.0f, point.z), moon * .55f, 4.5f));
            MoonBeam(room, hole, moon);
            propMesh.Add("rubble", new Vector3(point.x + .5f, 0, point.z - .3f), Quaternion.Euler(0, 40, 0), .8f);
            propMesh.Add("fern", new Vector3(point.x - .55f, 0, point.z + .4f), Quaternion.Euler(0, 110, 0), .8f);
        }

        static Material nightSky;
        static Material NightSky
        {
            get
            {
                if (!nightSky)
                {
                    nightSky = new Material(AssetLoader.EffectMaterial("", false));
                    nightSky.SetColor(ShaderIds.Color, new Color(.30f, .46f, .74f, 1));
                }

                return nightSky;
            }
        }

        /// <summary>Light you can see in the dusty air: soft sheets that cross each other.</summary>
        static void MoonBeam(Room room, Vector3 top, Color color)
        {
            const int sheets = 4;
            var mesh = new Mesh { name = "moon beam" };
            var vertices = new Vector3[sheets * 4];
            var uv = new Vector2[sheets * 4];
            var colors = new Color[sheets * 4];
            var triangles = new int[sheets * 6];
            for (int i = 0; i < sheets; i++)
            {
                float angle = i * Mathf.PI / sheets;
                var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int k = 0; k < 4; k++)
                {
                    bool low = k < 2;
                    bool right = k == 1 || k == 2;
                    vertices[i * 4 + k] = new Vector3(top.x, low ? .02f : top.y, top.z) + side * ((right ? 1 : -1) * (low ? 1.35f : .78f))
                        + (low ? new Vector3(.35f, 0, -.2f) : Vector3.zero);
                    uv[i * 4 + k] = new Vector2(right ? 1 : 0, .5f);
                    colors[i * 4 + k] = new Color(color.r, color.g, color.b, low ? .015f : .11f);
                }

                int v = i * 4;
                new[] { v, v + 1, v + 2, v, v + 2, v + 3 }.CopyTo(triangles, i * 6);
            }

            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            Helpers.NewObject("moon beam", room.root, mesh, AssetLoader.EffectMaterial("fx_glow")).transform.position = Vector3.zero;
        }

        /// <summary>The pieces that make a room special, after the walls are done.</summary>
        static void SetPieces(Room room)
        {
            if (biome.cut.isRock)
                RoomRails(room);
            if (biome == Biome.All[1])
                LavaGutters(room);
            if (biome != Biome.All[0])
                return;
            if (room.type is RoomType.Start or RoomType.Treasure or RoomType.Rest || Dice(room.id, DungeonRun.floor, 33) < .22f)
            {
                var point = room.center + new Vector3(-Mathf.Min(1.9f, room.HalfWidth - 1.6f), 0, Mathf.Min(1.7f, room.HalfHeight - 1.6f));
                if (room.WalkCode(point) == 0)
                    MoonHole(room, point);
            }
        }
    }
}
