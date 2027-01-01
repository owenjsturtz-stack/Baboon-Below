using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Checks many floors: every room can be reached and nothing overlaps.</summary>
    public static partial class TestRobot
    {
        /// <summary>Everything that must be right on a floor. Empty when it is.</summary>
        static string CheckFloor(int f)
        {
            string e = "";
            var R = World.rooms;
            int fi = f % 6;
            int fights = 0;
            int ends = 0;
            int secret = 0;
            int shops = 0;
            foreach (var room in R)
            {
                int need = 0;
                for (int d = 0; d < 4; d++)
                {
                    if (room.link[d] >= 0)
                        need |= 1 << d;
                }

                if (!World.Fits(room.map, need))
                    e += " room " + room.id + " " + room.type + " has a blocked door or an island;";
                if (room.type is RoomType.Combat or RoomType.Elite)
                    fights++;
                if (room.type is RoomType.Boss or RoomType.Exit)
                {
                    ends++;
                    if (room.links.Count != 1)
                        e += " the end has " + room.links.Count + " doors;";
                    if (room.type == RoomType.Boss != (fi % 2 == 1))
                        e += " wrong end;";
                    bool hole = false;
                    foreach (char letter in room.map)
                        hole |= letter == 'X';
                    if (!hole)
                        e += " no way down;";
                }

                if (room.type == RoomType.Secret)
                    secret++;
                if (room.type == RoomType.Shop)
                    shops++;
                bool roomy = !room.Fight && room.type is not (RoomType.Climb or RoomType.Challenge or RoomType.Exit);
                if (roomy)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        for (int z = -1; z <= 1; z++)
                        {
                            if (room.map[room.width / 2 + x, room.height / 2 + z] != '.')
                                e += " " + room.type + " has no free middle;";
                        }
                    }
                }

                if (room.type is RoomType.Levers or RoomType.Smith && (room.width < 7 || room.height < 7))
                    e += " " + room.type + " too small;";
                if (room.type == RoomType.Climb && Array.IndexOf(World.Letters(room), 'C') < 0)
                    e += " no tower;";
                if (room.walkable == null || room.walkable.Length != room.width * room.height * 4)
                    e += " grid;";
                if (room.ceilingHeight < 3.5f)
                    e += " too low;";
            }

            if (fights != 4 + (fi >= 2 ? 1 : 0))
                e += " " + fights + " fights;";
            if (ends != 1)
                e += " " + ends + " ends;";
            if (secret < 1 || secret > 2)
                e += " " + secret + " secret rooms;";
            if (shops != 1)
                e += " " + shops + " shops;";
            var got = new HashSet<int> { 0 };
            var todo = new List<Room> { R[0] };
            for (int i = 0; i < todo.Count; i++)
            {
                foreach (var corridor in todo[i].links)
                {
                    if (!corridor.secret && got.Add(corridor.Other(todo[i]).id))
                        todo.Add(corridor.Other(todo[i]));
                }
            }

            if (got.Count != R.Count - secret)
                e += " only " + got.Count + " of " + (R.Count - secret) + " rooms can be reached;";
            for (int i = 0; i < R.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (Clash(Ground(R[i]), Ground(R[j]), 2))
                        e += " rooms " + i + " and " + j + " touch;";
                }

                foreach (var corridor in World.links)
                {
                    if (corridor.roomA != R[i] && corridor.roomB != R[i] && Clash(Ground(R[i]), Ground(corridor), 1.2f))
                        e += " a corridor runs into room " + i + ";";
                }
            }

            for (int i = 0; i < World.links.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (Clash(Ground(World.links[i]), Ground(World.links[j]), .8f))
                        e += " two corridors cross;";
                }
            }

            foreach (var corridor in World.links)
            {
                var vector = corridor.roomB.center - corridor.roomA.center;
                if (Mathf.Abs(corridor.direction % 2 == 1 ? vector.z : vector.x) > .01f)
                    e += " a corridor is not straight;";
                var ground = Ground(corridor);
                if ((corridor.direction % 2 == 1 ? ground.z : ground.w) * 2 < 2.9f)
                    e += " a corridor is too short;";
            }

            return e;
        }

        /// <summary>Plans thousands of floors and checks every one of them, without building anything.</summary>
        static IEnumerator PlanTest(int count)
        {
            yield return new WaitForSeconds(.5f);
            int floors = 0;
            int bad = 0;
            int twice = 0;
            int same = 0;
            int rooms = 0;
            int links = 0;
            var style = new int[World.StyleName.Length];
            var len = new int[8];
            float longest = 0;
            float shortest = 99;
            float wide = 0;
            double ms = 0;
            double worst = 0;
            var kinds = new int[5];
            var stopwatch = new System.Diagnostics.Stopwatch();
            World.plainRooms = World.madeRooms = 0;
            string far = "";
            for (int k = 0; k < count; k++)
            {
                int seed = k * 7919 + 1;
                int last = -1;
                SetFloor(seed, k);
                for (int f = 0; f < 12; f++)
                {
                    stopwatch.Restart();
                    World.Plan(seed, f);
                    double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
                    ms += totalMilliseconds;
                    worst = Math.Max(worst, floors > 5 ? totalMilliseconds : 0);
                    floors++;
                    uint hashFloor = HashFloor();
                    string checkFloor = CheckFloor(f);
                    int p0 = World.plainRooms;
                    int m0 = World.madeRooms;
                    World.Plan(seed, f);
                    World.plainRooms = p0;
                    World.madeRooms = m0;
                    if (HashFloor() != hashFloor)
                        twice++;
                    if (checkFloor != "")
                    {
                        bad++;
                        if (bad < 12)
                            TestSettings.Log("BAD FLOOR seed " + seed + " floor " + f + " " + World.StyleName[World.style] + ":"
                                + checkFloor);
                    }

                    style[World.style]++;
                    if (World.style == last)
                        same++;
                    last = World.style;
                    rooms += World.rooms.Count;
                    float x0 = 0;
                    float x1 = 0;
                    float z0 = 0;
                    float z1 = 0;
                    foreach (var room in World.rooms)
                    {
                        var ground = Ground(room);
                        x0 = Mathf.Min(x0, ground.x - ground.z);
                        x1 = Mathf.Max(x1, ground.x + ground.z);
                        z0 = Mathf.Min(z0, ground.y - ground.w);
                        z1 = Mathf.Max(z1, ground.y + ground.w);
                    }

                    wide = Mathf.Max(wide, Mathf.Max(x1 - x0, z1 - z0));
                    foreach (var corridor in World.links)
                    {
                        links++;
                        var ground = Ground(corridor);
                        float s = (corridor.direction % 2 == 1 ? ground.z : ground.w) * 2;
                        if (s > longest)
                        {
                            longest = s;
                            far = "seed " + seed + " floor " + f + " " + World.StyleName[World.style];
                        }

                        shortest = Mathf.Min(shortest, s);
                        len[Mathf.Clamp((int)(s / 3), 0, 7)]++;
                        kinds[corridor.kind]++;
                    }
                }

                if (k % 25 == 0)
                    yield return null;
            }

            string st = "";
            for (int i = 0; i < style.Length; i++)
                st += " " + World.StyleName[i] + " " + style[i];
            int never = 0;
            string which = "";
            for (int i = 0; i < World.shownAt.Length; i++)
            {
                if (World.shownAt[i] == 0)
                {
                    never++;
                    which += " " + i;
                }
            }

            TestSettings.Log("PLANS " + floors + " floors, bad " + bad + ", different the second time " + twice
                + ", same kind twice in a row " + same + ", rooms " + (rooms / (float)floors).ToString("0.0") + " a floor, "
                + World.madeRooms + " made up, stayed empty " + World.plainRooms + ", widest floor " + wide.ToString("0") + " m, time "
                + (ms / floors).ToString("0.00") + " ms, worst " + worst.ToString("0.0"));
            TestSettings.Log("KINDS" + st);
            TestSettings.Log("CORRIDORS " + links + ", " + shortest.ToString("0.0") + " to " + longest.ToString("0.0") + " m (" + far
                + "), by length 0-3-6-9-12-15-18-21: " + string.Join(" ", len) + ", straight " + kinds[0] + " niche " + kinds[1] + " wide "
                + kinds[2] + " bridge " + kinds[3] + " long " + kinds[4]);
            TestSettings.Log("DRAWINGS " + World.shownAt.Length + ", never used " + never + which);
            TestSettings.Quit();
        }

        /// <summary>Paints the maps of the first six floors of some runs into one picture.</summary>
        static IEnumerator FloorPic(int first)
        {
            yield return new WaitForSeconds(.5f);
            const int S = 290;
            const int cols = 6;
            const int rowsN = 3;
            var colors = new Color32[S * cols * S * rowsN];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color32(14, 12, 18, 255);
            var pal = new Dictionary<char, Color>
            {
                ['#'] = new Color(.2f, .2f, .25f),
                ['B'] = new Color(.75f, .45f, .2f),
                ['b'] = new Color(.8f, .6f, .4f),
                ['C'] = new Color(1, .3f, .1f),
                ['L'] = new Color(1, .9f, .3f),
                ['~'] = new Color(.1f, .15f, .5f),
                ['Y'] = new Color(.1f, .4f, .4f),
                ['='] = new Color(1, .6f, .1f),
                ['H'] = new Color(1, .2f, 1),
                ['^'] = Color.red,
                ['v'] = new Color(1, .4f, .4f),
                ['A'] = new Color(.8f, 0, 0),
                ['o'] = new Color(.6f, .3f, 1),
                ['i'] = Color.green,
                ['y'] = new Color(.3f, .7f, .3f),
                ['X'] = Color.white
            };
            for (int k = 0; k < cols * rowsN; k++)
            {
                int seed = first + k / cols;
                int f = k % cols;
                SetFloor(seed, k / cols);
                World.Plan(seed, f);
                Vector2 lo = Vector2.one * 999;
                Vector2 hi = -lo;
                foreach (var room in World.rooms)
                {
                    lo = Vector2.Min(lo, new Vector2(room.center.x - room.HalfWidth, room.center.z - room.HalfHeight));
                    hi = Vector2.Max(hi, new Vector2(room.center.x + room.HalfWidth, room.center.z + room.HalfHeight));
                }

                float sc = Mathf.Min(2, (S - 12) / Mathf.Max(hi.x - lo.x, hi.y - lo.y));
                var mid = (lo + hi) * .5f;
                int ox = k % cols * S;
                int oy = (rowsN - 1 - k / cols) * S;
                TestSettings.Log("PIC seed " + seed + " floor " + f + " " + World.StyleName[World.style] + " sizes " + World.sizes
                    + " rooms " + World.rooms.Count + " size " + (hi - lo).ToString("0"));
                for (int x = 1; x < S; x++)
                {
                    for (int y = 1; y < S; y++)
                    {
                        var point = new Vector3(mid.x + (x - S * .5f) / sc, .5f, mid.y + (y - S * .5f) / sc);
                        Color color = Color.clear;
                        foreach (var room in World.rooms)
                        {
                            if (room.Contains(point, 0))
                            {
                                char tile = room.Tile(point);
                                if (tile == 'W')
                                    continue;
                                color = pal.TryGetValue(tile, out var pc) ? pc : room.type == RoomType.Combat ? new Color(.62f, .58f, .52f)
                                    : room.type == RoomType.Start ? new Color(.3f, .9f, .4f) : World.TypeCol(room.type) * .85f;
                            }
                        }

                        if (color.a == 0)
                        {
                            foreach (var corridor in World.links)
                            {
                                foreach (var corridorPart in corridor.parts)
                                {
                                    if (corridor.InPart(point, corridorPart, 0))
                                        color = corridorPart.pit ? Mathf.Abs(corridor.Across(point)) < .95f ? pal['='] : pal['~']
                                            : corridor.secret ? new Color(.35f, .35f, .45f) : new Color(.45f, .42f, .38f);
                                }
                            }
                        }

                        if (color.a > 0)
                        {
                            color.a = 1;
                            colors[(oy + y) * S * cols + ox + x] = color;
                        }
                    }
                }

                yield return null;
            }

            var texture = new Texture2D(S * cols, S * rowsN, TextureFormat.RGB24, false);
            texture.SetPixels32(colors);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(TestSettings.shots, "floors.png"), texture.EncodeToPNG());
            TestSettings.Log("PIC done");
            TestSettings.Quit();
        }
    }
}
