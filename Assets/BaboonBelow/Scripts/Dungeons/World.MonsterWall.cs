using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The stone shelf for the small monsters, on the wall behind the two long tables in the castle.</summary>
    public static partial class World
    {
        /// <summary>The middle of the shelf, at the wall, on its upper side.</summary>
        public static readonly Vector3 ShelfAt = new Vector3(8.5f, 1.16f, HallBackZ);
        public const float ShelfDeep = .36f;
        /// <summary>The shadows on the linen sheet: how far above the shelf, and how much bigger than the figures.</summary>
        public const float SheetLow = .58f;
        public const float ShadowSize = 1.3f;
        const float ShelfWide = 3.72f;

        static void MonsterWall(List<LightSource> lights)
        {
            AddBeam(wallMesh, ShelfAt + new Vector3(0, -.05f, ShelfDeep * .5f), new Vector3(ShelfWide * .5f, .05f, ShelfDeep * .5f), 1.3f, point => .95f);
            foreach (float x in new[] { -1.45f, 0, 1.45f })
            {
                AddBeam(wallMesh, ShelfAt + new Vector3(x, -.16f, .13f), new Vector3(.11f, .06f, .13f), 1.3f, point => .85f);
                AddBeam(wallMesh, ShelfAt + new Vector3(x, -.27f, .07f), new Vector3(.09f, .06f, .07f), 1.3f, point => .75f);
            }

            foreach (int side in new[] { -1, 1 })
            {
                var end = ShelfAt + new Vector3(side * (ShelfWide * .5f - .10f), 0, .17f);
                ruinMesh.Add("candles_wax", end, Quaternion.Euler(0, 40 * side, 0), .62f, 1);
                flames.Add((end + Vector3.up * .215f, .022f, 0, biome.torch));
                lights.Add(new LightSource(end + new Vector3(0, .36f, .25f), biome.torch * .62f, 3.2f));
            }
        }
    }
}
