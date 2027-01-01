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
        /// <summary>How walls and floors are built. The castle has its own way, so it has none.</summary>
        public StoneCut cut;
        public static readonly Biome[] All =
        {
            new Biome
            {
                name = "MOSSY CRYPT",
                cut = new StoneCut(),
                wall = "crypt_wall",
                floor = "crypt_floor",
                lay = "moss",
                music = "m_crypt",
                ambientSound = "a_crypt",
                sky = new Color(.150f, .195f, .245f),
                ground = new Color(.085f, .092f, .088f),
                torch = new Color(1.62f, .88f, .38f),
                fog = new Color(.040f, .062f, .075f),
                fogD = .036f,
                glow = new Color(.4f, 1f, .6f),
                accent = new Color(.45f, .95f, .55f),
                lay0 = 1f,
                hazard = "pit"
            },
            new Biome
            {
                name = "EMBER FORGE",
                cut = new StoneCut { rowLow = .52f, rowHigh = .78f, lengthLow = .80f, lengthHigh = 1.70f, slabLow = 1.0f, slabHigh = 1.9f, edge = .032f, uneven = .020f, tones = .13f, hues = .04f },
                wall = "forge_wall",
                floor = "forge_floor",
                lay = "ash",
                music = "m_forge",
                ambientSound = "a_forge",
                sky = new Color(.205f, .165f, .165f),
                ground = new Color(.190f, .085f, .050f),
                torch = new Color(1.70f, .78f, .30f),
                fog = new Color(.085f, .040f, .028f),
                fogD = .034f,
                glow = new Color(1.5f, .62f, .2f),
                accent = new Color(1f, .55f, .2f),
                props = new Color(1.02f, .86f, .78f),
                lay0 = .6f,
                hazard = "lava"
            },
            new Biome
            {
                name = "CRYSTAL DEEP",
                cut = new StoneCut { isRock = true, tones = .10f, picture = 2.8f },
                wall = "crystal_wall",
                floor = "crystal_floor",
                lay = "ice",
                music = "m_crystal",
                ambientSound = "a_crystal",
                sky = new Color(.215f, .225f, .285f),
                ground = new Color(.130f, .120f, .135f),
                torch = new Color(1.58f, .90f, .40f),
                fog = new Color(.036f, .042f, .066f),
                fogD = .034f,
                glow = new Color(.8f, 1.2f, 1.4f),
                accent = new Color(.5f, .85f, 1f),
                props = new Color(.96f, .97f, 1.03f),
                lay0 = .0f,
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
                cut = new StoneCut { rowLow = .58f, rowHigh = .74f, lengthLow = .90f, lengthHigh = 1.50f, slabLow = .95f, slabHigh = 1.10f, joint = .010f, edge = .024f, uneven = .010f, tones = .07f, hues = .03f },
                wall = "palace_wall",
                floor = "palace_floor",
                lay = "snow",
                music = "m_palace",
                ambientSound = "a_palace",
                sky = new Color(.190f, .255f, .385f),
                ground = new Color(.095f, .115f, .175f),
                torch = new Color(1.02f, .60f, .30f),
                fog = new Color(.062f, .088f, .140f),
                fogD = .032f,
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
        /// <summary>The same place again, to change something about it.</summary>
        public Biome Copy() => (Biome)MemberwiseClone();
    }
}
