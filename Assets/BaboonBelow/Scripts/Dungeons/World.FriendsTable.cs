using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The corner in the castle where friends meet: a round table with a map, tree stumps, and a wheel of candles above it.</summary>
    public static partial class World
    {
        const float TableSize = .74f;
        const float StumpSize = .82f;
        /// <summary>The middle of the round table.</summary>
        public static readonly Vector3 TableAt = new Vector3(-8.80f, 0, -4.6f);
        public const float TableTop = .785f * TableSize;
        /// <summary>The first stump belongs to somebody from the castle, the others to friends. Given as turns around the table.</summary>
        static readonly float[] seatTurns = { 196, 262, 322, 22 };

        public static int Seats => seatTurns.Length;

        /// <summary>A place on a stump, and the turn towards the table.</summary>
        public static (Vector3 place, float yaw) Seat(int i)
        {
            var away = Quaternion.Euler(0, seatTurns[i], 0) * Vector3.forward;
            // a baboon has its body a little above its feet, so it sinks into the stump
            return (TableAt + away * 1.13f + Vector3.up * .13f, seatTurns[i] + 180);
        }

        static void FriendsCorner(List<LightSource> lights, Action<Vector3, Vector3, float, string> solid)
        {
            campMesh.Add("rug_rings", TableAt + Vector3.up * .014f, Quaternion.Euler(0, 20, 0), 1.28f, 1);
            campMesh.Add("table_round", TableAt, Quaternion.Euler(0, 40, 0), TableSize);
            solid(TableAt + Vector3.up * (TableTop - .04f), new Vector3(1.20f, .08f, 1.20f), 0, "table");
            solid(TableAt + Vector3.up * .25f, new Vector3(.62f, .5f, .62f), 0, "table");
            campMesh.Add("map_sheet", TableAt + new Vector3(.06f, TableTop + .004f, -.02f), Quaternion.Euler(0, 64, 0), .80f, 1);
            mg.Add("r_cup", TableAt + new Vector3(-.10f, TableTop, .47f), Quaternion.Euler(0, 40, 0), .55f, 1);
            mi.Add("i_banana", TableAt + new Vector3(.38f, TableTop + .02f, .28f), Quaternion.Euler(0, 110, 0), 1, 1);
            for (int i = 0; i < Seats; i++)
            {
                var foot = TableAt + Quaternion.Euler(0, seatTurns[i], 0) * Vector3.forward * 1.13f;
                campMesh.Add("stump_seat", foot, Quaternion.Euler(0, i * 97, 0), StumpSize);
                solid(foot + Vector3.up * (.22f * StumpSize), new Vector3(.52f, .44f * StumpSize, .52f), 0, "bench");
            }

            // the wheel with candles, on a chain from the beams of the ceiling
            var wheel = TableAt + Vector3.up * 2.55f;
            const float big = 1.15f;
            campMesh.Add("wheel_light", wheel, Quaternion.Euler(0, 15, 0), big, 1);
            ruinMesh.Add("chain_heavy", wheel + Vector3.up * (.93f * big), Quaternion.identity, new Vector3(.7f, 1.37f, .7f), 1);
            for (int k = 0; k < 6; k++)
                flames.Add((wheel + Quaternion.Euler(0, 15 + k * 60 + 30, 0) * Vector3.right * (.70f * big) + Vector3.up * (.27f * big), .06f * big, 0, biome.torch));
            lights.Add(new LightSource(wheel + Vector3.down * .2f, biome.torch * .85f, 5.5f));
            // the red flags with the face of the king
            foreach (float z in new[] { -6.45f, -2.85f })
                propMesh.Add("banner", new Vector3(-HallWallX + .30f, 4.6f, z), Quaternion.Euler(0, 90, 0), 1.35f, 1);
        }
    }
}
