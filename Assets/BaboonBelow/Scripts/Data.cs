using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    public enum WK { Fist, Club, Sword, Hammer, Dagger, Spear, Axe, Rang, Fire, Frost, Storm, Bow, Shield, Scythe, Claws, Cannon }
    [Flags] public enum Aff { None = 0, Burning = 1, Freezing = 2, Shocking = 4, Vampiric = 8, Keen = 16, Heavy = 32, Swift = 64, Lucky = 128 }

    public sealed class WeaponDef
    {
        public WK k; public string name, mesh, special, what; public float dmg, tip, from, rad, wide, knock = 1, crit = .05f, min = 1.7f, cd = .26f, cost = 1, regen; public int price; public bool free; public Color col; public string set;
        public bool Caster => regen > 0; /// <summary>The newest weapons are painted on the armor picture.</summary>
        public Material Mat => Res.Char(set ?? (k >= WK.Scythe ? "Gear" : "Items"));
        public static readonly WeaponDef[] All = {
            new WeaponDef { k = WK.Fist, name = "Bare Knuckles", dmg = 11, tip = .05f, from = 0, rad = .115f, knock = 1.05f, min = 1.35f, cd = .2f, special = "Power Punch", what = "Your next punch hits like a train", col = new Color(1,.85f,.6f), free = true },
            new WeaponDef { k = WK.Club, name = "Spiky Club", mesh = "w_club", dmg = 17, tip = .56f, from = .16f, rad = .11f, knock = 1.5f, special = "Ground Pound", what = "Smash the floor and knock everyone away", col = new Color(.9f,.6f,.35f), free = true },
            new WeaponDef { k = WK.Sword, name = "Vine Cutter", mesh = "w_sword", dmg = 17, tip = .80f, from = .14f, rad = .06f, knock = .8f, crit = .14f, special = "Wind Slash", what = "Send a slash flying forward", col = new Color(.6f,.9f,1f), price = 6 },
            new WeaponDef { k = WK.Hammer, name = "Grumble Hammer", mesh = "w_hammer", dmg = 31, tip = .52f, from = .30f, rad = .12f, wide = .15f, knock = 2.4f, min = 2.1f, cd = .5f, special = "Earthquake", what = "Shake the room and stun everything", col = new Color(1f,.7f,.3f), price = 12 },
            new WeaponDef { k = WK.Dagger, name = "Fang", mesh = "w_dagger", dmg = 11, tip = .36f, from = .08f, rad = .06f, knock = .45f, crit = .28f, min = 1.5f, cd = .15f, special = "Fan of Fangs", what = "Throw five ghost fangs", col = new Color(1f,.95f,.8f), price = 6 },
            new WeaponDef { k = WK.Spear, name = "Feather Spear", mesh = "w_spear", dmg = 16, tip = 1.10f, from = .70f, rad = .07f, knock = 1f, crit = .1f, special = "Sky Lunge", what = "Dash forward and pierce everything", col = new Color(.5f,1f,.85f), price = 10 },
            new WeaponDef { k = WK.Axe, name = "Double Axe", mesh = "w_axe", dmg = 22, tip = .52f, from = .30f, rad = .12f, wide = .10f, knock = 1.3f, min = 1.9f, cd = .32f, special = "Whirlwind", what = "The axe spins around you", col = new Color(1f,.4f,.35f), price = 10 },
            new WeaponDef { k = WK.Rang, name = "Bananarang", mesh = "w_rang", dmg = 14, tip = .20f, from = .05f, rad = .10f, knock = .8f, special = "Banana Split", what = "Throw three at once", col = new Color(1f,.88f,.3f), price = 8 },
            new WeaponDef { k = WK.Fire, name = "Ember Staff", mesh = "w_fire", dmg = 10, tip = .56f, from = .25f, rad = .09f, special = "Fireball", what = "Shoot exploding fireballs", col = new Color(1f,.5f,.15f), price = 15, cost = .34f, regen = .20f },
            new WeaponDef { k = WK.Frost, name = "Frost Wand", mesh = "w_frost", dmg = 9, tip = .46f, from = .18f, rad = .08f, special = "Ice Shards", what = "Shoot shards that freeze", col = new Color(.6f,.9f,1f), price = 15, cost = .25f, regen = .24f },
            new WeaponDef { k = WK.Storm, name = "Storm Scepter", mesh = "w_storm", dmg = 10, tip = .50f, from = .2f, rad = .08f, special = "Chain Lightning", what = "Zap jumps from enemy to enemy", col = new Color(.8f,.7f,1f), price = 18, cost = .34f, regen = .21f },
            new WeaponDef { k = WK.Bow, name = "Bone Crossbow", mesh = "w_bow", dmg = 9, tip = .40f, from = .1f, rad = .09f, special = "Bolt", what = "Aim and shoot, bolts go through enemies", col = new Color(1f,.8f,.6f), price = 14, cost = .20f, regen = .30f, crit = .12f },
            new WeaponDef { k = WK.Shield, name = "Sun Shield", mesh = "w_shield", dmg = 13, tip = 0, from = 0, rad = .27f, knock = 2f, min = 1.5f, special = "Shield Toss", what = "Blocks hits. Throw it to bounce between enemies", col = new Color(1f,.82f,.35f), price = 14 },
            new WeaponDef { k = WK.Scythe, name = "Moon Scythe", mesh = "w_scythe", dmg = 23, tip = .74f, from = .30f, rad = .08f, wide = .20f, knock = 1.3f, crit = .10f, min = 1.9f, cd = .36f, special = "Soul Reap", what = "Spin around and heal for every enemy you cut", col = new Color(.55f,1f,.85f), price = 22 },
            new WeaponDef { k = WK.Claws, name = "Tiger Claws", mesh = "w_claws", dmg = 10.5f, tip = .30f, from = .04f, rad = .10f, knock = .55f, crit = .22f, min = 1.25f, cd = .13f, special = "Pounce", what = "Leap at an enemy and shred everything there", col = new Color(1f,.62f,.25f), price = 16 },
            new WeaponDef { k = WK.Cannon, name = "Banana Cannon", mesh = "w_cannon", dmg = 11, tip = .42f, from = .05f, rad = .10f, knock = 1.2f, special = "Banana Bomb", what = "Shoots bananas that explode", col = new Color(1f,.85f,.25f), price = 25, cost = .34f, regen = .20f } };
    }

    /// <summary>One weapon you own: which kind, how rare, how upgraded and its bonus powers. Fits in one number.</summary>
    public struct Wpn
    {
        public WK k; public int rar, lvl; public Aff aff;
        public Wpn(WK k, int rar = 0, int lvl = 0, Aff aff = Aff.None) { this.k = k; this.rar = rar; this.lvl = lvl; this.aff = aff; }
        /// <summary>A hammer of the sixth kind is the ban hammer. Only the owner can have it.</summary>
        public WeaponDef D => rar == 5 && k == WK.Hammer ? BanHammer.Def : WeaponDef.All[(int)k];
        public int Pack => (int)k | rar << 4 | lvl << 7 | (int)aff << 11;
        public static Wpn Unpack(int v, bool owner = false) => new Wpn((WK)(v & 15), Mathf.Min(owner && (v & 15) == (int)WK.Hammer ? 5 : 4, v >> 4 & 7), v >> 7 & 15, (Aff)(v >> 11 & 255));
        public static readonly string[] RarName = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Only for the owner" };
        public static readonly Color[] RarCol = { new Color(.82f,.82f,.80f), new Color(.45f,.95f,.40f), new Color(.35f,.70f,1f), new Color(.80f,.45f,1f), new Color(1f,.70f,.20f), new Color(1f,.45f,.25f) };
        public Color Col => RarCol[rar];
        public float Dmg => D.dmg * (1 + .17f * Mathf.Min(rar, 4) + .14f * lvl);
        public string Name { get { string s = D.name; if (lvl > 0) s += " +" + lvl; return s; } }
        public static readonly Aff[] AffAll = { Aff.Burning, Aff.Freezing, Aff.Shocking, Aff.Vampiric, Aff.Keen, Aff.Heavy, Aff.Swift, Aff.Lucky };
        public static string AffText(Aff a) => a switch { Aff.Burning => "Burning: sets enemies on fire", Aff.Freezing => "Freezing: slows, then freezes", Aff.Shocking => "Shocking: zaps a second enemy", Aff.Vampiric => "Vampiric: heals you on kills", Aff.Keen => "Keen: +15% crit chance", Aff.Heavy => "Heavy: +60% knockback", Aff.Swift => "Swift: special charges faster", Aff.Lucky => "Lucky: enemies drop more bananas", _ => "" };
        public string Lines { get { string s = Mathf.RoundToInt(Dmg) + " damage\n" + D.special + ": " + D.what; foreach (var a in AffAll) if ((aff & a) != 0) s += "\n" + AffText(a); return s; } }
        /// <summary>Rolls a random weapon. Deeper floors and luck give better ones.</summary>
        public static Wpn Roll(Rng r, List<int> pool, int floor, float luck)
        {
            float l = floor * .35f + luck; int rar = r.Weighted(6, 3.5f + l, .8f + l * .9f, .1f + l * .45f, l * .16f); var k = pool.Count > 0 ? pool[r.I(pool.Count)] : 1; if (k == 0) k = 1; int n = rar >= 4 ? 2 : rar >= 2 ? 1 : 0; Aff a = Aff.None; for (int i = 0; i < n; i++) a |= AffAll[r.I(AffAll.Length)]; return new Wpn((WK)k, rar, 0, a);
        }
    }

    public enum Fam { Fire, Frost, Storm, Primal, Fortune, Arsenal }
    public enum Bn
    {
        EmberFists, Meltdown, VolcanoSlam, SparkPlug, HotTemper, Wildfire, ColdKnuckles, Shatter, IceArmor, FrostNova, ColdSnap, ChainBop, ThunderClap, StaticFur, Overcharge, StormRunner, HeavyHands, SilverbackSlam, WarCry, Vampire, Berserk, ThickSkull, BigBanana,
        Magnet, GoldenTouch, Lucky, CritBananas, Bargain, TreasureNose, BoomerArm, TwinThrow, ParryMaster, ReturnToSender, OrbitSkulls, LittleBuddy, DeathFromAbove, NineLives, GiantGrip, Count
    }
    public sealed class BoonDef
    {
        public Bn id; public string name; public Fam fam; public Func<int, string> text; public int max; public BoonDef(Bn i, string n, Fam f, int m, Func<int, string> t) { id = i; name = n; fam = f; max = m; text = t; }
        public static readonly Color[] FamCol = { new Color(1f,.48f,.18f), new Color(.45f,.85f,1f), new Color(.78f,.62f,1f), new Color(.55f,.95f,.40f), new Color(1f,.85f,.25f), new Color(1f,.55f,.60f) };
        public static readonly int[] FamIcon = { 9, 10, 8, 11, 12, 1 };
        public static readonly BoonDef[] All = {
            new BoonDef(Bn.EmberFists, "Ember Fists", Fam.Fire, 5, l => $"Your hits set enemies on fire for {3 * l} damage a second"),
            new BoonDef(Bn.Meltdown, "Meltdown", Fam.Fire, 4, l => $"Burning enemies explode when they die, dealing {18 + 12 * l}"),
            new BoonDef(Bn.VolcanoSlam, "Volcano Slam", Fam.Fire, 4, l => $"Ground slams spit out {2 + l} fireballs"),
            new BoonDef(Bn.SparkPlug, "Spark Plug", Fam.Fire, 4, l => $"Every 6th hit fires a chasing fireball for {12 + 8 * l}"),
            new BoonDef(Bn.HotTemper, "Hot Temper", Fam.Fire, 4, l => $"Getting hurt gives +{25 * l}% damage for 5 seconds"),
            new BoonDef(Bn.Wildfire, "Wildfire", Fam.Fire, 3, l => $"Fire burns {40 * l}% hotter and jumps to nearby enemies"),
            new BoonDef(Bn.ColdKnuckles, "Cold Knuckles", Fam.Frost, 4, l => $"Hits chill enemies by {15 + 10 * l}%. At 100% they freeze solid"),
            new BoonDef(Bn.Shatter, "Shatter", Fam.Frost, 4, l => $"+{40 * l}% damage to frozen enemies"),
            new BoonDef(Bn.IceArmor, "Ice Armor", Fam.Frost, 4, l => $"Blocks one hit completely every {13 - 2 * l} seconds"),
            new BoonDef(Bn.FrostNova, "Frost Nova", Fam.Frost, 3, l => $"When you get hurt, freeze everything within {2.5f + l * .5f} metres"),
            new BoonDef(Bn.ColdSnap, "Cold Snap", Fam.Frost, 3, l => $"Your specials chill nearby enemies by {35 * l}%"),
            new BoonDef(Bn.ChainBop, "Chain Bop", Fam.Storm, 4, l => $"Hits zap {l} more nearby " + (l == 1 ? "enemy" : "enemies")),
            new BoonDef(Bn.ThunderClap, "Thunder Clap", Fam.Storm, 4, l => $"Clap your hands: thunder deals {16 + 10 * l} and stuns"),
            new BoonDef(Bn.StaticFur, "Static Fur", Fam.Storm, 4, l => $"Enemies that hurt you get zapped for {12 + 10 * l}"),
            new BoonDef(Bn.Overcharge, "Overcharge", Fam.Storm, 4, l => $"Specials charge {35 * l}% faster"),
            new BoonDef(Bn.StormRunner, "Storm Runner", Fam.Storm, 3, l => $"Moving fast zaps the nearest enemy for {8 + 6 * l}"),
            new BoonDef(Bn.HeavyHands, "Heavy Hands", Fam.Primal, 6, l => $"+{15 * l}% hit damage"),
            new BoonDef(Bn.SilverbackSlam, "Silverback Slam", Fam.Primal, 4, l => $"Ground slams deal +{50 * l}% and reach further"),
            new BoonDef(Bn.WarCry, "War Cry", Fam.Primal, 4, l => $"Beat your chest: the whole team deals +{20 + 10 * l}% for 8 seconds"),
            new BoonDef(Bn.Vampire, "Vampire Baboon", Fam.Primal, 3, l => $"Heal {1 + l} health for every enemy you beat"),
            new BoonDef(Bn.Berserk, "Berserk", Fam.Primal, 4, l => $"+{30 * l}% damage while below 40% health"),
            new BoonDef(Bn.ThickSkull, "Thick Skull", Fam.Primal, 4, l => $"Take {10 * l}% less damage"),
            new BoonDef(Bn.BigBanana, "Big Breakfast", Fam.Primal, 5, l => $"+{20 * l} maximum health"),
            new BoonDef(Bn.Magnet, "Banana Magnet", Fam.Fortune, 3, l => $"+{20 * l}% bananas, pulled from {2 + 2 * l} metres away"),
            new BoonDef(Bn.GoldenTouch, "Golden Touch", Fam.Fortune, 3, l => $"{2 * l}% chance that a beaten enemy drops a golden banana"),
            new BoonDef(Bn.Lucky, "Lucky Monkey", Fam.Fortune, 5, l => $"+{8 * l}% chance for critical hits"),
            new BoonDef(Bn.CritBananas, "Banana Crits", Fam.Fortune, 4, l => $"Critical hits deal +{40 * l}% and drop bananas"),
            new BoonDef(Bn.Bargain, "Bargain Baboon", Fam.Fortune, 3, l => $"Shops are {15 * l}% cheaper"),
            new BoonDef(Bn.TreasureNose, "Treasure Nose", Fam.Fortune, 3, l => $"Weapons and boons you find are better (luck +{l})"),
            new BoonDef(Bn.BoomerArm, "Boomer Arm", Fam.Arsenal, 4, l => $"Thrown weapons deal +{50 * l}%"),
            new BoonDef(Bn.TwinThrow, "Twin Throw", Fam.Arsenal, 2, l => $"Throwing a weapon throws {l} extra ghost " + (l == 1 ? "copy" : "copies")),
            new BoonDef(Bn.ParryMaster, "Parry Master", Fam.Arsenal, 3, l => $"After a parry, your next hit deals x{2 + l}"),
            new BoonDef(Bn.ReturnToSender, "Return to Sender", Fam.Arsenal, 3, l => $"Slapped shots deal +{100 * l}% and chase enemies"),
            new BoonDef(Bn.OrbitSkulls, "Orbiting Skulls", Fam.Arsenal, 4, l => $"{l} " + (l == 1 ? "skull circles" : "skulls circle") + " you and bites enemies"),
            new BoonDef(Bn.LittleBuddy, "Little Buddy", Fam.Arsenal, 4, l => $"A friendly slime follows you and spits for {8 + 6 * l}"),
            new BoonDef(Bn.DeathFromAbove, "Death From Above", Fam.Arsenal, 4, l => $"Hits while you are in the air deal +{35 * l}%"),
            new BoonDef(Bn.NineLives, "Nine Lives", Fam.Primal, 2, l => $"Get back up {l}x when you would be knocked out"),
            new BoonDef(Bn.GiantGrip, "Giant Grip", Fam.Arsenal, 4, l => $"Weapons are {12 * l}% bigger and deal +{8 * l}%") };
    }

    /// <summary>What you carry during one run: weapons, boons and bananas.</summary>
    public static class Me
    {
        public static readonly int[] boon = new int[(int)Bn.Count]; public static readonly Wpn[] wpn = { new Wpn(WK.Fist), new Wpn(WK.Club) }; /// <summary>The spare weapon on your back.</summary>
        public static Wpn back = new Wpn(WK.Fist); public static int bananas, golden, rerolls, livesUsed, secondWind; public static float hotUntil, cryUntil, cryAmt, parryUntil; public static int kills, floorsDone; public static float dealt; public static readonly List<int> order = new List<int>();
        public static int L(Bn b) => boon[(int)b]; public static bool Has(Bn b) => boon[(int)b] > 0;
        public static void Reset()
        {
            Array.Clear(boon, 0, boon.Length); order.Clear(); var d = Save.D; back = new Wpn(WK.Fist); wpn[0] = new Wpn(WK.Fist); wpn[1] = new Wpn((WK)(d.weapons.Contains(d.startWeapon) ? d.startWeapon : 1)); bananas = 20 * Up(Upg.Pocket); golden = 0; rerolls = Up(Upg.Reroll); livesUsed = 0; secondWind = Up(Upg.SecondWind); hotUntil = cryUntil = parryUntil = -1; kills = 0; dealt = 0; floorsDone = 0; bonusHp = 0; cryAmt = 0;
        }
        public static int Up(Upg u) => Save.D.up[(int)u];
        public static float MaxHp => 100 + 10 * Up(Upg.Fur) + 20 * L(Bn.BigBanana) + bonusHp + Mathf.Round(Wear.S(Gs.Health)) + Hero.Hp; public static float bonusHp;
        public static float Luck => L(Bn.TreasureNose) * 1.2f + Up(Upg.Luck) * .25f + Wear.S(Gs.Luck);
        public static float BananaMul => (1 + .1f * Up(Upg.Luck)) * (1 + .2f * L(Bn.Magnet)) * (1 + .01f * Wear.S(Gs.Banana) + Relic.Bananas) * Events.Bananas;
        public static float PriceMul => 1 - .15f * L(Bn.Bargain);
        public static float LaunchMul => 1 + .05f * Up(Upg.Palms) + Wear.S(Gs.Jump) * .01f; public static float SlamMul => (1 + .5f * L(Bn.SilverbackSlam)) * (1 + .05f * Up(Upg.Arms)); public static float SlamR => 2.3f + .45f * L(Bn.SilverbackSlam);
        /// <summary>All damage bonuses that do not depend on the target.</summary>
        public static float DmgMul(bool melee)
        {
            float m = 1 + .05f * Up(Upg.Arms) + Hero.Dmg + .01f * Wear.S(melee ? Gs.Melee : Gs.Power); if (melee) m += .15f * L(Bn.HeavyHands) + .08f * L(Bn.GiantGrip); float t = Time.time; if (t < hotUntil) m += .25f * L(Bn.HotTemper); if (t < cryUntil) m += cryAmt; var p = Player.Me; if (p != null && p.hp < p.maxHp * .4f) m += .3f * L(Bn.Berserk); if (Rig.I.airTime > .35f) m += .35f * L(Bn.DeathFromAbove); return m * Owner.Strong;
        }
        public static void AddBoon(Bn b, int n) { int i = (int)b; int o = boon[i]; boon[i] = Mathf.Min(BoonDef.All[i].max, boon[i] + n); if (!order.Contains(i)) order.Add(i); if (!Save.D.seenBoons.Contains(i)) { Save.D.seenBoons.Add(i); Save.Dirty(); } var p = Player.Me; if (b == Bn.BigBanana && p != null) { int d = 20 * (boon[i] - o); p.maxHp = MaxHp; p.Heal(d + 10); } }
    }

    public enum Upg { Fur, Arms, Palms, Luck, Pocket, SecondWind, Reroll, Head, Count }
    public sealed class UpgDef
    {
        public string name, what; public int max, cost, step; public int icon;
        public int Price(int lvl) => cost + step * lvl;
        public static readonly UpgDef[] All = {
            new UpgDef { name = "Thick Fur", what = "+10 maximum health", max = 6, cost = 3, step = 3, icon = 4 }, new UpgDef { name = "Strong Arms", what = "+5% damage", max = 6, cost = 4, step = 3, icon = 11 }, new UpgDef { name = "Springy Palms", what = "+5% push power, so you run and hop further", max = 4, cost = 4, step = 4, icon = 14 }, new UpgDef { name = "Banana Luck", what = "+10% bananas and a little luck", max = 5, cost = 4, step = 3, icon = 12 },
            new UpgDef { name = "Pocket Change", what = "Start each run with +20 bananas", max = 4, cost = 3, step = 3, icon = 3 }, new UpgDef { name = "Second Wind", what = "Get back up once more per run", max = 2, cost = 15, step = 15, icon = 4 }, new UpgDef { name = "Fresh Picks", what = "Reroll boon choices once more per run", max = 4, cost = 5, step = 5, icon = 15 }, new UpgDef { name = "Head Start", what = "Begin each run with a boon choice", max = 1, cost = 20, step = 0, icon = 5 } };
    }

    /// <summary>Goals that pay out golden bananas once.</summary>
    public sealed class Feat
    {
        public string name, what; public int pay; public Func<bool> done; public Feat(string n, string w, int p, Func<bool> d) { name = n; what = w; pay = p; done = d; }
        static SaveData S => Save.D;
        public static readonly Feat[] All = {
            new Feat("First Bonk", "Beat 1 enemy", 1, () => S.kills >= 1), new Feat("Pest Control", "Beat 100 enemies", 4, () => S.kills >= 100), new Feat("Exterminator", "Beat 1000 enemies", 15, () => S.kills >= 1000), new Feat("Getting Deeper", "Reach floor 3", 3, () => S.bestFloor >= 3), new Feat("Hot Feet", "Reach floor 5", 6, () => S.bestFloor >= 5),
            new Feat("Rock Breaker", "Beat Old Mossjaw", 4, () => S.kindKills[(int)EK.Mossjaw] > 0), new Feat("Worm Food", "Beat Magmaw", 7, () => S.kindKills[(int)EK.Magmaw] > 0), new Feat("New King", "Beat the Mandrill King", 15, () => S.wins >= 1), new Feat("Long Live the King", "Win 5 runs", 25, () => S.wins >= 5), new Feat("Bottomless", "Finish a deeper loop", 20, () => S.bestLoop >= 1),
            new Feat("Nice Swing", "Reach a 15 hit combo", 3, () => S.bestCombo >= 15), new Feat("Drum Solo", "Reach a 40 hit combo", 10, () => S.bestCombo >= 40), new Feat("Slam Dunk", "Hit enemies with 25 ground slams", 4, () => S.slams >= 25), new Feat("Not Today", "Parry 20 attacks", 6, () => S.parries >= 20), new Feat("Fetch", "Hit 50 enemies with thrown weapons", 5, () => S.thrown >= 50),
            new Feat("Banana Baron", "Collect 1000 bananas", 6, () => S.bananasTotal >= 1000), new Feat("Good Friend", "Help 3 friends back up", 5, () => S.revives >= 3), new Feat("Collector", "Try 20 different boons", 6, () => S.seenBoons.Count >= 20), new Feat("Boon Master", "Try every boon", 20, () => S.seenBoons.Count >= (int)Bn.Count), new Feat("Armoury", "Unlock every weapon", 15, () => S.weapons.Count >= WeaponDef.All.Length),
            new Feat("Daily Baboon", "Finish a daily run", 5, () => S.dailyDone > 0), new Feat("Cursed", "Win with curse 1 or more", 12, () => S.maxCurse >= 2), new Feat("Very Cursed", "Win with curse 5 or more", 40, () => S.maxCurse >= 6), new Feat("Speedy", "Win in under 30 minutes", 20, () => S.bestTime > 0 && S.bestTime < 1800),
            new Feat("Web Cutter", "Beat the Velvet Widow", 7, () => S.kindKills[(int)EK.Widow] > 0), new Feat("Dressed Up", "Wear four pieces of armor", 4, () => S.worn[0] != 0 && S.worn[1] != 0 && S.worn[2] != 0 && S.worn[3] != 0), new Feat("Matching Outfit", "Wear a full armor set", 8, () => { for (int i = 0; i < 6; i++) if (Wear.Full(i)) return true; return false; }), new Feat("Fashion Museum", "Find 18 kinds of armor", 15, () => S.seenGear.Count >= 18),
            new Feat("Growing Up", "Reach level 5", 4, () => S.level >= 5), new Feat("Big Baboon", "Reach level 15", 12, () => S.level >= 15), new Feat("Treasure Nose", "Find 3 relics", 5, () => S.relics.Count >= 3), new Feat("Curator", "Find all relics", 30, () => S.relics.Count >= Relic.All.Length), new Feat("Stop, Thief!", "Catch 3 Banana Thieves", 6, () => S.thieves >= 3),
            new Feat("Strange Weather", "Play 5 floors with an event", 5, () => S.events >= 5), new Feat("World Traveller", "Open every portal", 8, () => (S.realms & 7) == 7), new Feat("Best Friends", "Add a friend", 5, () => S.friends.list.Count > 0) };
        public static void Check()
        {
            for (int i = 0; i < All.Length; i++) if (!S.feats.Contains(i) && All[i].done()) { S.feats.Add(i); S.golden += All[i].pay; Save.Dirty(); UI.Toast("FEAT: " + All[i].name, All[i].what + "  +" + All[i].pay + " golden", 5, U.Hex("FFC83A")); Snd.Ui("golden"); }
        }
    }

    /// <summary>Extra difficulty you can switch on after your first win. Each level adds one rule and pays more.</summary>
    public static class Curse
    {
        public static readonly string[] Text = { "No curse", "Enemies are 15% tougher", "Enemies hit 15% harder", "More elite enemies", "Healing is 30% weaker", "Enemies attack faster", "Shops cost 30% more", "Traps are everywhere", "Enemies are another 25% tougher", "Bosses are furious", "You only get one life" };
        public static int Lv => Run.curse; public static float Hp => (Lv >= 1 ? 1.15f : 1) * (Lv >= 8 ? 1.25f : 1); public static float Dmg => Lv >= 2 ? 1.15f : 1; public static float Elite => Lv >= 3 ? 1.8f : 1; public static float Heal => Lv >= 4 ? .7f : 1; public static float Speed => Lv >= 5 ? 1.18f : 1; public static float Price => Lv >= 6 ? 1.3f : 1; public static bool Traps => Lv >= 7; public static bool Fury => Lv >= 9; public static bool OneLife => Lv >= 10; public static float Pay => 1 + .25f * Lv;
    }
}
