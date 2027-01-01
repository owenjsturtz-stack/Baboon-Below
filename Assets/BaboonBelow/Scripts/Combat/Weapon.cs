using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>One weapon you own: which kind, how rare, how upgraded and its bonus powers. Fits in one number.</summary>
    public struct Weapon
    {
        public WeaponKind kind;
        public int rarity, level;
        public WeaponBonus bonuses;
        public Weapon(WeaponKind weaponKind, int rar = 0, int lvl = 0, WeaponBonus weaponBonus = WeaponBonus.None)
        {
            this.kind = weaponKind;
            this.rarity = rar;
            this.level = lvl;
            this.bonuses = weaponBonus;
        }

        /// <summary>A hammer of the sixth kind is the ban hammer. Only the owner can have it.</summary>
        public WeaponType Type => rarity == 5 && kind == WeaponKind.Hammer ? BanHammer.HammerType : WeaponType.All[(int)kind];
        public int Pack => (int)kind | rarity << 4 | level << 7 | (int)bonuses << 11;

        public static Weapon Unpack(int value, bool owner = false) => new Weapon((WeaponKind)(value & 15),
            Mathf.Min(owner && (value & 15) == (int)WeaponKind.Hammer ? 5 : 4, value >> 4 & 7), value >> 7 & 15,
            (WeaponBonus)(value >> 11 & 255));
        public static readonly string[] RarName = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Only for the owner" };
        public static readonly Color[] RarCol =
        {
            new Color(.82f, .82f, .80f),
            new Color(.45f, .95f, .40f),
            new Color(.35f, .70f, 1f),
            new Color(.80f, .45f, 1f),
            new Color(1f, .70f, .20f),
            new Color(1f, .45f, .25f)
        };
        public Color Tint => RarCol[rarity];
        public float Damage => Type.damage * (1 + .17f * Mathf.Min(rarity, 4) + .14f * level);

        public string Name
        {
            get
            {
                string text = Type.name;
                if (level > 0)
                    text += " +" + level;
                return text;
            }
        }

        public static readonly WeaponBonus[] AffAll =
        {
            WeaponBonus.Burning, WeaponBonus.Freezing, WeaponBonus.Shocking, WeaponBonus.Vampiric, WeaponBonus.Keen, WeaponBonus.Heavy,
            WeaponBonus.Swift, WeaponBonus.Lucky
        };
        public static string AffText(WeaponBonus weaponBonus) => weaponBonus switch
        {
            WeaponBonus.Burning => "Burning: sets enemies on fire",
            WeaponBonus.Freezing => "Freezing: slows, then freezes",
            WeaponBonus.Shocking => "Shocking: zaps a second enemy",
            WeaponBonus.Vampiric => "Vampiric: heals you on kills",
            WeaponBonus.Keen => "Keen: +15% crit chance",
            WeaponBonus.Heavy => "Heavy: +60% knockback",
            WeaponBonus.Swift => "Swift: special charges faster",
            WeaponBonus.Lucky => "Lucky: enemies drop more bananas",
            _ => ""
        };
        public string Lines
        {
            get
            {
                string text = Mathf.RoundToInt(Damage) + " damage\n" + Type.special + ": " + Type.what;
                foreach (var weaponBonus in AffAll)
                {
                    if ((bonuses & weaponBonus) != 0)
                        text += "\n" + AffText(weaponBonus);
                }

                return text;
            }
        }

        /// <summary>Rolls a random weapon. Deeper floors and luck give better ones.</summary>
        public static Weapon Roll(SeededRandom random, List<int> pool, int floor, float luck)
        {
            float length = floor * .35f + luck;
            int weighted = random.Weighted(6, 3.5f + length, .8f + length * .9f, .1f + length * .45f, length * .16f);
            var k = pool.Count > 0 ? pool[random.IntBelow(pool.Count)] : 1;
            if (k == 0)
                k = 1;
            int count = weighted >= 4 ? 2 : weighted >= 2 ? 1 : 0;
            WeaponBonus none = WeaponBonus.None;
            for (int i = 0; i < count; i++)
                none |= AffAll[random.IntBelow(AffAll.Length)];
            return new Weapon((WeaponKind)k, weighted, 0, none);
        }
    }
}
