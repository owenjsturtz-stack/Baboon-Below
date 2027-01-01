using UnityEngine;

namespace BB
{
    /// <summary>The look of one world: colors, stones, light and sounds.</summary>
    public sealed class Biome
    {
        public string name, wall, floor, lay, music, ambientSound;
        public Color sky, ground, torch, fog, glow, accent;
        public float fogD;
        public float lay0;
        public float bright = 1;
        public string hazard;
        public Color props = Color.white;
        public static readonly Biome[] All =
        {
            new Biome
            {
                name = "MOSSY CRYPT",
                wall = "crypt_wall",
                floor = "crypt_floor",
                lay = "moss",
                music = "m_crypt",
                ambientSound = "a_crypt",
                sky = new Color(.22f, .27f, .30f),
                ground = new Color(.13f, .15f, .13f),
                torch = new Color(1.25f, .72f, .34f),
                fog = new Color(.050f, .082f, .085f),
                fogD = .040f,
                glow = new Color(.4f, 1f, .6f),
                accent = new Color(.45f, .95f, .55f),
                lay0 = 1f,
                hazard = "pit"
            },
            new Biome
            {
                name = "EMBER FORGE",
                wall = "forge_wall",
                floor = "forge_floor",
                lay = "ash",
                music = "m_forge",
                ambientSound = "a_forge",
                sky = new Color(.30f, .21f, .19f),
                ground = new Color(.27f, .12f, .07f),
                torch = new Color(1.4f, .62f, .24f),
                fog = new Color(.125f, .050f, .030f),
                fogD = .036f,
                glow = new Color(1.5f, .62f, .2f),
                accent = new Color(1f, .55f, .2f),
                props = new Color(1.02f, .86f, .78f),
                lay0 = .6f,
                hazard = "lava"
            },
            new Biome
            {
                name = "CRYSTAL DEEP",
                wall = "crystal_wall",
                floor = "crystal_floor",
                lay = "ice",
                music = "m_crystal",
                ambientSound = "a_crystal",
                sky = new Color(.25f, .25f, .42f),
                ground = new Color(.16f, .12f, .25f),
                torch = new Color(.50f, .95f, 1.30f),
                fog = new Color(.052f, .050f, .130f),
                fogD = .034f,
                glow = new Color(.8f, 1.2f, 1.4f),
                accent = new Color(.5f, .85f, 1f),
                props = new Color(.84f, .88f, 1.14f),
                lay0 = .55f,
                hazard = "pit"
            },
            new Biome
            {
                name = "BABOON CASTLE",
                wall = "hall_wall",
                floor = "hall_floor",
                lay = "moss",
                music = "m_camp",
                ambientSound = "a_camp",
                sky = new Color(.30f, .28f, .38f),
                ground = new Color(.26f, .20f, .19f),
                torch = new Color(1.35f, .80f, .42f),
                fog = new Color(.085f, .062f, .095f),
                fogD = .011f,
                glow = Color.white,
                accent = new Color(1f, .75f, .3f),
                lay0 = .55f,
                hazard = "pit"
            },
            new Biome
            {
                name = "FROZEN PALACE",
                wall = "hall_wall",
                floor = "hall_floor",
                lay = "snow",
                music = "m_palace",
                ambientSound = "a_palace",
                sky = new Color(.30f, .36f, .54f),
                ground = new Color(.18f, .20f, .32f),
                torch = new Color(.62f, .85f, 1.35f),
                fog = new Color(.105f, .130f, .215f),
                fogD = .036f,
                glow = new Color(.8f, 1.1f, 1.5f),
                accent = new Color(.62f, .80f, 1f),
                props = new Color(.86f, .92f, 1.12f),
                lay0 = 1f,
                hazard = "pit"
            }
        };
        /// <summary>The castle between runs.</summary>
        public static Biome Camp => All[3];
        public bool IsCamp => this == All[3];
    }
}
