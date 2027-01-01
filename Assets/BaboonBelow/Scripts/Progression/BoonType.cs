using System;
using UnityEngine;

namespace BB
{
    /// <summary>One boon: its name, text, family and highest level.</summary>
    public sealed class BoonType
    {
        public BoonKind id;
        public string name;
        public BoonFamily family;
        public Func<int, string> text;
        public int maxLevel;
        public BoonType(BoonKind boonKind, string label, BoonFamily boonFamily, int m, Func<int, string> t)
        {
            id = boonKind;
            name = label;
            family = boonFamily;
            maxLevel = m;
            text = t;
        }

        public static readonly Color[] FamCol =
        {
            new Color(1f, .48f, .18f),
            new Color(.45f, .85f, 1f),
            new Color(.78f, .62f, 1f),
            new Color(.55f, .95f, .40f),
            new Color(1f, .85f, .25f),
            new Color(1f, .55f, .60f)
        };
        public static readonly int[] FamIcon = { 9, 10, 8, 11, 12, 1 };
        public static readonly BoonType[] All =
        {
            new BoonType(BoonKind.EmberFists, "Ember Fists", BoonFamily.Fire, 5,
                l => $"Your hits set enemies on fire for {3 * l} damage a second"),
            new BoonType(BoonKind.Meltdown, "Meltdown", BoonFamily.Fire, 4,
            l => $"Burning enemies explode when they die, dealing {18 + 12 * l}"),
            new BoonType(BoonKind.VolcanoSlam, "Volcano Slam", BoonFamily.Fire, 4, l => $"Ground slams spit out {2 + l} fireballs"),
            new BoonType(BoonKind.SparkPlug, "Spark Plug", BoonFamily.Fire, 4,
            l => $"Every 6th hit fires a chasing fireball for {12 + 8 * l}"),
            new BoonType(BoonKind.HotTemper, "Hot Temper", BoonFamily.Fire, 4, l => $"Getting hurt gives +{25 * l}% damage for 5 seconds"),
            new BoonType(BoonKind.Wildfire, "Wildfire", BoonFamily.Fire, 3,
            l => $"Fire burns {40 * l}% hotter and jumps to nearby enemies"),
            new BoonType(BoonKind.ColdKnuckles, "Cold Knuckles", BoonFamily.Frost, 4,
            l => $"Hits chill enemies by {15 + 10 * l}%. At 100% they freeze solid"),
            new BoonType(BoonKind.Shatter, "Shatter", BoonFamily.Frost, 4, l => $"+{40 * l}% damage to frozen enemies"),
            new BoonType(BoonKind.IceArmor, "Ice Armor", BoonFamily.Frost, 4, l => $"Blocks one hit completely every {13 - 2 * l} seconds"),
            new BoonType(BoonKind.FrostNova, "Frost Nova", BoonFamily.Frost, 3,
            l => $"When you get hurt, freeze everything within {2.5f + l * .5f} metres"),
            new BoonType(BoonKind.ColdSnap, "Cold Snap", BoonFamily.Frost, 3, l => $"Your specials chill nearby enemies by {35 * l}%"),
            new BoonType(BoonKind.ChainBop, "Chain Bop", BoonFamily.Storm, 4,
            l => $"Hits zap {l} more nearby " + (l == 1 ? "enemy" : "enemies")),
            new BoonType(BoonKind.ThunderClap, "Thunder Clap", BoonFamily.Storm, 4,
            l => $"Clap your hands: thunder deals {16 + 10 * l} and stuns"),
            new BoonType(BoonKind.StaticFur, "Static Fur", BoonFamily.Storm, 4, l => $"Enemies that hurt you get zapped for {12 + 10 * l}"),
            new BoonType(BoonKind.Overcharge, "Overcharge", BoonFamily.Storm, 4, l => $"Specials charge {35 * l}% faster"),
            new BoonType(BoonKind.StormRunner, "Storm Runner", BoonFamily.Storm, 3,
            l => $"Moving fast zaps the nearest enemy for {8 + 6 * l}"),
            new BoonType(BoonKind.HeavyHands, "Heavy Hands", BoonFamily.Primal, 6, l => $"+{15 * l}% hit damage"),
            new BoonType(BoonKind.SilverbackSlam, "Silverback Slam", BoonFamily.Primal, 4,
            l => $"Ground slams deal +{50 * l}% and reach further"),
            new BoonType(BoonKind.WarCry, "War Cry", BoonFamily.Primal, 4,
            l => $"Beat your chest: the whole team deals +{20 + 10 * l}% for 8 seconds"),
            new BoonType(BoonKind.Vampire, "Vampire Baboon", BoonFamily.Primal, 3, l => $"Heal {1 + l} health for every enemy you beat"),
            new BoonType(BoonKind.Berserk, "Berserk", BoonFamily.Primal, 4, l => $"+{30 * l}% damage while below 40% health"),
            new BoonType(BoonKind.ThickSkull, "Thick Skull", BoonFamily.Primal, 4, l => $"Take {10 * l}% less damage"),
            new BoonType(BoonKind.BigBanana, "Big Breakfast", BoonFamily.Primal, 5, l => $"+{20 * l} maximum health"),
            new BoonType(BoonKind.Magnet, "Banana Magnet", BoonFamily.Fortune, 3,
            l => $"+{20 * l}% bananas, pulled from {2 + 2 * l} metres away"),
            new BoonType(BoonKind.GoldenTouch, "Golden Touch", BoonFamily.Fortune, 3,
            l => $"{2 * l}% chance that a beaten enemy drops a golden banana"),
            new BoonType(BoonKind.Lucky, "Lucky Monkey", BoonFamily.Fortune, 5, l => $"+{8 * l}% chance for critical hits"),
            new BoonType(BoonKind.CritBananas, "Banana Crits", BoonFamily.Fortune, 4,
            l => $"Critical hits deal +{40 * l}% and drop bananas"),
            new BoonType(BoonKind.Bargain, "Bargain Baboon", BoonFamily.Fortune, 3, l => $"Shops are {15 * l}% cheaper"),
            new BoonType(BoonKind.TreasureNose, "Treasure Nose", BoonFamily.Fortune, 3,
            l => $"Weapons and boons you find are better (luck +{l})"),
            new BoonType(BoonKind.BoomerArm, "Boomer Arm", BoonFamily.Arsenal, 4, l => $"Thrown weapons deal +{50 * l}%"),
            new BoonType(BoonKind.TwinThrow, "Twin Throw", BoonFamily.Arsenal, 2,
            l => $"Throwing a weapon throws {l} extra ghost " + (l == 1 ? "copy" : "copies")),
            new BoonType(BoonKind.ParryMaster, "Parry Master", BoonFamily.Arsenal, 3, l => $"After a parry, your next hit deals x{2 + l}"),
            new BoonType(BoonKind.ReturnToSender, "Return to Sender", BoonFamily.Arsenal, 3,
            l => $"Slapped shots deal +{100 * l}% and chase enemies"),
            new BoonType(BoonKind.OrbitSkulls, "Orbiting Skulls", BoonFamily.Arsenal, 4,
            l => $"{l} " + (l == 1 ? "skull circles" : "skulls circle") + " you and bites enemies"),
            new BoonType(BoonKind.LittleBuddy, "Little Buddy", BoonFamily.Arsenal, 4,
            l => $"A friendly slime follows you and spits for {8 + 6 * l}"),
            new BoonType(BoonKind.DeathFromAbove, "Death From Above", BoonFamily.Arsenal, 4,
            l => $"Hits while you are in the air deal +{35 * l}%"),
            new BoonType(BoonKind.NineLives, "Nine Lives", BoonFamily.Primal, 2, l => $"Get back up {l}x when you would be knocked out"),
            new BoonType(BoonKind.GiantGrip, "Giant Grip", BoonFamily.Arsenal, 4, l => $"Weapons are {12 * l}% bigger and deal +{8 * l}%")
        };
    }
}
