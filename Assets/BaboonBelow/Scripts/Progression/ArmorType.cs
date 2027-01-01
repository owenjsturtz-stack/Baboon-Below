using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>One kind of helmet, chest plate, bracers or charm.</summary>
    public sealed class ArmorType
    {
        public string name, mesh;
        public int slot, set;
        public ArmorStat main;
        public Color color;
        public static readonly string[] SlotName = { "HELMET", "CHEST", "BRACERS", "CHARM" };
        public static readonly string[] SetName =
        {
            "Vine Weave",
            "Bone Hunter",
            "Iron Guard",
            "Emberforged",
            "Frostborn",
            "Mandrill Royalty"
        };
        public static readonly string[] SetText =
        {
            "Heal 8 after every fight",
            "+15% hit damage",
            "Take 10% less damage",
            "Some hits set enemies on fire",
            "Some hits chill enemies",
            "+30% bananas and more luck"
        };
        public static readonly Color[] SetCol =
        {
            new Color(.55f, .9f, .35f),
            new Color(.95f, .88f, .70f),
            new Color(.72f, .80f, .95f),
            new Color(1, .52f, .18f),
            new Color(.55f, .88f, 1),
            new Color(1, .78f, .25f)
        };
        static readonly string[, ] names =
        {
            {
                "Leafy Cap",
                "Bark Vest",
                "Vine Wraps"
            },
            {
                "Horned Skullcap",
                "Rib Cage Mail",
                "Spiked Bracers"
            },
            {
                "Guard Helmet",
                "Knight's Plate",
                "Iron Gauntlets"
            },
            {
                "Lava Crown",
                "Magma Plate",
                "Ember Bands"
            },
            {
                "Ice Spire Helm",
                "Frost Mail",
                "Glacier Cuffs"
            },
            {
                "Jewel Crown",
                "Golden Sun Plate",
                "Royal Bracelets"
            }
        };
        static readonly ArmorStat[] stat =
        {
            ArmorStat.Health,
            ArmorStat.Melee,
            ArmorStat.Armor,
            ArmorStat.Power,
            ArmorStat.Charge,
            ArmorStat.Luck
        };
        public static readonly ArmorType[] All = Make();
        static ArmorType[] Make()
        {
            var armorTypes = new List<ArmorType>();
            var part = new[] { "a_helm", "a_chest", "a_hand" };
            for (int s = 0; s < 6; s++)
            {
                for (int p = 0; p < 3; p++)
                    armorTypes.Add(new ArmorType { name = names[s, p], mesh = part[p] + s, slot = p, set = s, main = stat[s],
                        color = SetCol[s] });
            }

            armorTypes.Add(new ArmorType { name = "Fang Necklace", mesh = "a_charm0", slot = 3, set = -1, main = ArmorStat.Crit,
                color = new Color(1, .95f, .8f) });
            armorTypes.Add(new ArmorType { name = "Ruby Heart", mesh = "a_charm1", slot = 3, set = -1, main = ArmorStat.Health,
                color = new Color(1, .35f, .4f) });
            armorTypes.Add(new ArmorType { name = "Banana Charm", mesh = "a_charm2", slot = 3, set = -1, main = ArmorStat.Banana,
                color = new Color(1, .85f, .3f) });
            armorTypes.Add(new ArmorType { name = "Seeing Eye", mesh = "a_charm3", slot = 3, set = -1, main = ArmorStat.Charge,
                color = new Color(.4f, .85f, 1) });
            return armorTypes.ToArray();
        }
    }
}
