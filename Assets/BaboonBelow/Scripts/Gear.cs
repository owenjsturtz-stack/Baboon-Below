using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What armor can do for you.</summary>
    public enum Gs { Armor, Health, Melee, Power, Luck, Banana, Jump, Charge, Crit, Regen, Count }

    /// <summary>One kind of helmet, chest plate, bracers or charm.</summary>
    public sealed class GearDef
    {
        public string name, mesh; public int slot, set; public Gs main; public Color col;
        public static readonly string[] SlotName = { "HELMET", "CHEST", "BRACERS", "CHARM" };
        public static readonly string[] SetName = { "Vine Weave", "Bone Hunter", "Iron Guard", "Emberforged", "Frostborn", "Mandrill Royalty" };
        public static readonly string[] SetText = { "Heal 8 after every fight", "+15% hit damage", "Take 10% less damage", "Some hits set enemies on fire", "Some hits chill enemies", "+30% bananas and more luck" };
        public static readonly Color[] SetCol = { new Color(.55f, .9f, .35f), new Color(.95f, .88f, .70f), new Color(.72f, .80f, .95f), new Color(1, .52f, .18f), new Color(.55f, .88f, 1), new Color(1, .78f, .25f) };
        static readonly string[,] names = { { "Leafy Cap", "Bark Vest", "Vine Wraps" }, { "Horned Skullcap", "Rib Cage Mail", "Spiked Bracers" }, { "Guard Helmet", "Knight's Plate", "Iron Gauntlets" }, { "Lava Crown", "Magma Plate", "Ember Bands" }, { "Ice Spire Helm", "Frost Mail", "Glacier Cuffs" }, { "Jewel Crown", "Golden Sun Plate", "Royal Bracelets" } }; static readonly Gs[] stat = { Gs.Health, Gs.Melee, Gs.Armor, Gs.Power, Gs.Charge, Gs.Luck };
        public static readonly GearDef[] All = Make();
        static GearDef[] Make()
        {
            var l = new List<GearDef>(); var part = new[] { "a_helm", "a_chest", "a_hand" }; for (int s = 0; s < 6; s++) for (int p = 0; p < 3; p++) l.Add(new GearDef { name = names[s, p], mesh = part[p] + s, slot = p, set = s, main = stat[s], col = SetCol[s] });
            l.Add(new GearDef { name = "Fang Necklace", mesh = "a_charm0", slot = 3, set = -1, main = Gs.Crit, col = new Color(1, .95f, .8f) }); l.Add(new GearDef { name = "Ruby Heart", mesh = "a_charm1", slot = 3, set = -1, main = Gs.Health, col = new Color(1, .35f, .4f) }); l.Add(new GearDef { name = "Banana Charm", mesh = "a_charm2", slot = 3, set = -1, main = Gs.Banana, col = new Color(1, .85f, .3f) }); l.Add(new GearDef { name = "Seeing Eye", mesh = "a_charm3", slot = 3, set = -1, main = Gs.Charge, col = new Color(.4f, .85f, 1) }); return l.ToArray();
        }
    }

    /// <summary>One piece of armor you own: its kind, how rare it is and its bonus powers. Fits in one number, 0 means nothing.</summary>
    public struct Gear
    {
        public int id, rar, q, a, b, c; public GearDef D => GearDef.All[id]; public Color Col => Wpn.RarCol[rar];
        public int Pack => id + 1 | rar << 5 | q << 8 | a << 11 | b << 15 | c << 19;
        public static Gear Of(int v) => new Gear { id = Mathf.Clamp((v & 31) - 1, 0, GearDef.All.Length - 1), rar = Mathf.Min(4, v >> 5 & 7), q = v >> 8 & 7, a = v >> 11 & 15, b = v >> 15 & 15, c = v >> 19 & 15 };
        static readonly float[] unit = { 4, 10, 5, 6, .5f, 8, 4, 8, 3, 1.5f }, slotMul = { 1, 1.3f, .8f, 1.5f }, plate = { 3, 6, 2, 0 };
        static readonly string[] text = { "% less damage taken", " health", "% hit damage", "% special damage", " luck", "% bananas", "% jump power", "% faster specials", "% critical hits", " health after each fight" };
        float Q => .85f + q * .043f; float Main => unit[(int)D.main] * slotMul[D.slot] * (1 + .35f * rar) * Q; float Bonus(int s) => unit[s - 1] * (.65f + .13f * rar) * Q;
        /// <summary>Adds everything this piece gives to the list.</summary>
        public void Sum(float[] o) { o[(int)Gs.Armor] += plate[D.slot] * (1 + .25f * rar) * Q; o[(int)D.main] += Main; if (a > 0) o[a - 1] += Bonus(a); if (b > 0) o[b - 1] += Bonus(b); if (c > 0) o[c - 1] += Bonus(c); }
        public float Score { get { var o = new float[(int)Gs.Count]; Sum(o); float s = 0; for (int i = 0; i < o.Length; i++) s += o[i] / unit[i]; return s; } }
        static string Num(int i, float v) => "+" + (i == (int)Gs.Luck || i == (int)Gs.Regen ? v.ToString("0.0") : Mathf.Max(1, Mathf.RoundToInt(v)).ToString()) + text[i];
        public string Lines { get { var o = new float[(int)Gs.Count]; Sum(o); string s = ""; for (int i = 0; i < o.Length; i++) if (o[i] > 0) s += (s == "" ? "" : "\n") + Num(i, o[i]); if (D.set >= 0) s += "\n<color=#" + ColorUtility.ToHtmlStringRGB(D.col) + ">" + GearDef.SetName[D.set] + "</color> <size=85%>(" + Wear.Pieces(D.set) + "/3)  " + GearDef.SetText[D.set] + "</size>"; return s; } }
        public string Head => "<color=#" + ColorUtility.ToHtmlStringRGB(Col) + ">" + Wpn.RarName[rar] + "</color>";
        public int Scrap => 1 + rar * rar;
        public static Gear Roll(Rng r, int floor, float luck, int minRar = 0)
        {
            float l = floor * .33f + luck; int rar = Mathf.Max(minRar, r.Weighted(6, 3.2f + l, .7f + l * .85f, .1f + l * .42f, l * .14f)); var g = new Gear { rar = Mathf.Min(4, rar), q = r.I(8) }; g.id = r.P(.16f) ? 18 + r.I(4) : r.I(18); int n = g.rar; if (n > 0) g.a = 1 + r.I((int)Gs.Count); if (n > 1) g.b = 1 + r.I((int)Gs.Count); if (n > 3) g.c = 1 + r.I((int)Gs.Count); return g;
        }
    }

    /// <summary>The armor you wear and the pieces lying in your armoury.</summary>
    public static class Wear
    {
        static readonly float[] sum = new float[(int)Gs.Count]; static readonly int[] pieces = new int[6]; public static float S(Gs s) => sum[(int)s]; public static int Pieces(int set) => set < 0 ? 0 : pieces[set]; public static bool Full(int set) => pieces[set] >= 3; public const int Max = 40;
        public static void Refresh()
        {
            Array.Clear(sum, 0, sum.Length); Array.Clear(pieces, 0, 6); foreach (int v in Save.D.worn) { if (v == 0) continue; var g = Gear.Of(v); g.Sum(sum); if (g.D.set >= 0) pieces[g.D.set]++; } if (Full(0)) sum[(int)Gs.Regen] += 8; if (Full(1)) sum[(int)Gs.Melee] += 15; if (Full(2)) sum[(int)Gs.Armor] += 10; if (Full(5)) { sum[(int)Gs.Banana] += 30; sum[(int)Gs.Luck] += 1; } sum[(int)Gs.Armor] = Mathf.Min(55, sum[(int)Gs.Armor]);
        }
        /// <summary>Puts a piece on. The old one goes to the armoury.</summary>
        public static void On(int v)
        {
            var g = Gear.Of(v); var d = Save.D; int s = g.D.slot; d.gear.Remove(v); if (d.worn[s] != 0) d.gear.Insert(0, d.worn[s]); d.worn[s] = v; if (!d.seenGear.Contains(g.id)) d.seenGear.Add(g.id); Trim(); Changed();
        }
        /// <summary>Sends a piece to the armoury without putting it on.</summary>
        public static void Store(int v) { var d = Save.D; d.gear.Insert(0, v); int id = Gear.Of(v).id; if (!d.seenGear.Contains(id)) d.seenGear.Add(id); Trim(); Changed(); }
        public static void Off(int s) { var d = Save.D; if (d.worn[s] == 0) return; d.gear.Insert(0, d.worn[s]); d.worn[s] = 0; Trim(); Changed(); }
        /// <summary>Turns a piece into golden bananas.</summary>
        public static void Scrap(int v) { if (!Save.D.gear.Remove(v)) return; int n = Gear.Of(v).Scrap; Save.D.golden += n; Snd.Ui("buy"); Changed(); }
        /// <summary>Remembers the best piece of every kind for the stands in the castle.</summary>
        static void Trim() { var g = Save.D.gear; while (g.Count > Max) { int w = 0; for (int i = 1; i < g.Count; i++) if (Gear.Of(g[i]).Score < Gear.Of(g[w]).Score) w = i; Save.D.golden += Gear.Of(g[w]).Scrap; g.RemoveAt(w); } }
        static void Changed() { Refresh(); Save.Dirty(); var p = Player.Me; if (p == null) return; float o = p.maxHp; p.maxHp = Me.MaxHp; if (p.maxHp > o) p.hp += p.maxHp - o; p.hp = Mathf.Min(p.hp, p.maxHp); p.Dress(); p.SendInfo(); }
        public static int Best(int id) { int b = -1; void T(int v) { if (v == 0) return; var g = Gear.Of(v); if (g.id == id) b = Mathf.Max(b, g.rar); } foreach (int v in Save.D.worn) T(v); foreach (int v in Save.D.gear) T(v); return b; }
    }

    /// <summary>Experience: every fight makes your baboon a little stronger, for good.</summary>
    public static class Hero
    {
        static readonly string[] titles = { "Banana Cadet", "Vine Swinger", "Bone Breaker", "Dungeon Runner", "Relic Hunter", "Temple Raider", "Boss Basher", "Golden Ape", "Mandrill Slayer", "Baboon Legend" };
        public static int Level => Save.D.level; public static int Need(int lv) => 60 + 40 * (lv - 1) + 3 * (lv - 1) * (lv - 1); public static string Title(int lv) => titles[Mathf.Clamp(lv / 4, 0, titles.Length - 1)];
        public static float Dmg => .01f * Mathf.Min(40, Level - 1); public static float Hp => 2 * Mathf.Min(40, Level - 1); public static int gained;
        public static void Add(int n)
        {
            if (n <= 0 || Tests.bot && !Main.testing) return; var d = Save.D; d.xp += n; d.xpTotal += n; gained += n; bool up = false; while (d.xp >= Need(d.level)) { d.xp -= Need(d.level); d.level++; int g = d.level % 5 == 0 ? 6 : 2; d.golden += g; up = true; UI.Toast("LEVEL " + d.level + "!", (d.level % 4 == 0 ? "New title: " + Title(d.level) + "   " : "") + "+1% damage, +2 health, +" + g + " golden", 4, new Color(1, .85f, .35f)); }
            Save.Dirty(); if (!up) return; Snd.Jingle("levelup"); var p = Player.Me; if (p != null) { p.maxHp = Me.MaxHp; p.Heal(p.maxHp * .3f, false); p.SendInfo(); Fx.Shock(p.Feet, 2.2f, new Color(1, .85f, .3f), .6f, 1.4f); for (int i = 0; i < 22; i++) { var o = U.OnCircle(U.R(0, 6.28f), U.R(.4f, .9f)); Fx.Emit(Fx.T.Star, p.Feet + o, Vector3.up * U.R(1, 2.6f), .16f, 1.2f, new Color(1, .85f, .35f)); } } Feat.Check();
        }
    }

    /// <summary>Rare treasures. Each one stays on show in the castle and makes every banana count a little more.</summary>
    public sealed class Relic
    {
        public string name, mesh, line; public Relic(string n, string m, string l) { name = n; mesh = m; line = l; }
        public static readonly Relic[] All = {
            new Relic("Golden Ape Idol", "r_idol", "The first king, carved by his mother"), new Relic("Endless Mango Cup", "r_cup", "It is never quite empty"), new Relic("Shaman's Mask", "r_mask", "It winks when you look away"), new Relic("Frozen Hourglass", "r_glass", "Five o'clock forever"), new Relic("Dragon Egg", "r_egg", "Warm. Probably fine"), new Relic("Spirit Lantern", "r_lamp", "Something in there is humming"),
            new Relic("Key to Nothing", "r_key", "Fits every lock that does not exist"), new Relic("Bone Flute", "r_flute", "Rattlers love this song"), new Relic("Lucky Coin", "r_coin", "Baboons on both sides"), new Relic("Storm in a Ball", "r_orb", "Do not shake"), new Relic("Heart of the Mountain", "r_gem", "It still beats, very slowly") };
        /// <summary>A relic you do not have yet, or -1.</summary>
        public static int Next(Rng r) { var l = new List<int>(); for (int i = 0; i < All.Length; i++) if (!Save.D.relics.Contains(i)) l.Add(i); return l.Count == 0 ? -1 : l[r.I(l.Count)]; }
        public static float Bananas => .02f * Save.D.relics.Count;
        public static void Take(int i) { if (i < 0 || Save.D.relics.Contains(i)) return; Save.D.relics.Add(i); Save.D.golden += 5; Save.Dirty(); Snd.Jingle("rare"); UI.Toast("RELIC: " + All[i].name.ToUpper(), All[i].line + "   +5 golden, +2% bananas forever", 5, new Color(1, .82f, .3f)); HUD.Pulse(new Color(1, .82f, .3f), .8f); Hero.Add(40); Feat.Check(); }
    }
}
