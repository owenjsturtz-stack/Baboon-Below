using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The show pieces of the castle: portals, armor, weapons, relics, trophies and the baboons who hang around.</summary>
    public static partial class Camp
    {
        static Transform shows; static string showKey = ""; static readonly Transform[] swirl = new Transform[3]; static readonly TextMeshPro[] portalT = new TextMeshPro[3]; static float sealedAt; static Transform kingBanana;
        static readonly string[] needs = { "", "Beat Old Mossjaw to open", "Beat Magmaw to open" };
        public static bool Open_(int realm) => (Save.D.realms & 1 << realm) != 0;
        static string Hex(Color c) => "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">";

        static void Portals()
        {
            for (int i = 0; i < 3; i++)
            {
                var p = World.PortalAt(i); var bm = Biome.All[i]; var a = UI.Text(root, bm.name, 2.5f, Color.Lerp(bm.accent, Color.white, .35f)); a.transform.localPosition = p + new Vector3(.62f, 4.72f, 0); a.transform.localRotation = Quaternion.Euler(0, 270, 0); var b = UI.Text(root, "", 1.35f, UI.Cream); b.transform.localPosition = p + new Vector3(.62f, 4.38f, 0); b.transform.localRotation = Quaternion.Euler(0, 270, 0); portalT[i] = b;
            }
            PortalLook();
        }
        static void PortalLook()
        {
            for (int i = 0; i < 3; i++)
            {
                bool on = Open_(i); var bm = Biome.All[i]; var p = World.PortalAt(i); if (swirl[i]) U.Kill(swirl[i].gameObject); var c = on ? bm.accent : new Color(.16f, .17f, .22f); swirl[i] = World.Swirl(root, p + new Vector3(.10f, 1.97f, 0), 90, 2.76f, 2.76f, c, on ? Color.Lerp(bm.accent, Color.white, .55f) * 1.2f : new Color(.05f, .05f, .07f), true, on ? 1 : .55f); if (portalT[i]) portalT[i].text = on ? "Step in to start here" : needs[i];
            }
        }
        /// <summary>Walking into a portal starts a run in that world.</summary>
        static void PortalTick(float dt)
        {
            var h = Rig.I.head; for (int i = 0; i < 3; i++)
            {
                var p = World.PortalAt(i); if (Open_(i) && U.P(dt * 9)) { float a = U.R(0, 6.28f); var o = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * U.R(.9f, 1.35f); Fx.Emit(Fx.T.Glow, p + new Vector3(.1f, 1.97f, 0) + o, new Vector3(U.R(.2f, .8f), 0, 0) - o * .5f, U.R(.05f, .12f), 1.1f, Biome.All[i].accent); }
                if (h.x > p.x - .05f || Mathf.Abs(h.z - p.z) > 1.35f || h.y > 3.6f || startAsked || Run.phase != Phase.Camp) continue; if (!Open_(i)) { if (Time.time > sealedAt) { sealedAt = Time.time + 3; UI.Toast("SEALED", needs[i], 2.2f, new Color(.7f, .75f, .9f)); Snd.Ui("deny"); Rig.I.Launch(new Vector3(4, 2, 0)); } } else if (Net.IsHost) { startAsked = true; Snd.Play("portal", p + Vector3.up * 2, 1); Run.Begin(false, i); } else if (Time.time > sealedAt) { sealedAt = Time.time + 3; UI.Toast("THE HOST GOES FIRST", "", 1.6f, Color.white); }
            }
        }

        // ---------- everything you have earned so far
        static void Displays()
        {
            var d = Save.D; string key = d.weapons.Count + "/" + d.relics.Count + "/" + d.realms + "/" + d.wins + "/" + d.bossKills; for (int i = 0; i < 18; i++) key += Wear.Best(i) + 1; if (key == showKey && shows) return; if (showKey != "" && shows) PortalLook(); showKey = key; if (shows) U.Kill(shows.gameObject); shows = new GameObject("displays").transform; shows.SetParent(root, false); Material dark = World.darkM, items = World.itemM, gear = World.gearM; var A = new List<(string, Vector3, Quaternion, Vector3)>(); var B = new List<(string, Vector3, Quaternion, Vector3)>(); var C = new List<(string, Vector3, Quaternion, Vector3)>(); var D = new List<(string, Vector3, Quaternion, Vector3)>(); var G = new List<(string, Vector3, Quaternion, Vector3)>();
            // weapons on the two racks: yours shine, the rest are only stone copies
            var rq = Quaternion.Euler(0, 270, 0); for (int k = 1; k < WeaponDef.All.Length; k++)
            {
                var w = WeaponDef.All[k]; int n = k - 1, rack = n / 8, row = n % 8 / 4, col = n % 4; float hx = (new[] { -.8f, -.27f, .27f, .8f })[col] * .86f, hy = (row == 0 ? .92f : .42f) * 1.32f; var p = new Vector3(World.X2 - .02f, .75f, rack == 0 ? 4.35f : 6.35f) + rq * new Vector3(hx, hy, .20f); bool flat = w.k == WK.Shield || w.k == WK.Rang || w.k == WK.Bow; var up = row == 0 ? Vector3.up : Vector3.down; var q = Quaternion.LookRotation(up, flat ? Vector3.left : Vector3.forward); bool own = d.weapons.Contains(k) || w.free; float s = w.k == WK.Spear || w.k == WK.Scythe ? .80f : w.k == WK.Shield ? .9f : 1; (w.k >= WK.Scythe ? own ? B : D : own ? A : C).Add((w.mesh, p, q, Vector3.one * s));
            }
            // six stands, one for every set of armor
            for (int s = 0; s < 6; s++)
            {
                var at = new Vector3(11.2f, 0, 8.1f + s * .72f); for (int k = 0; k < 3; k++)
                {
                    int id = s * 3 + k; var to = Wear.Best(id) >= 0 ? B : D; string m = GearDef.All[id].mesh; if (k < 2) { to.Add((m, at + Vector3.up * .40f, rq, Vector3.one * 1.2f)); continue; } foreach (int side in new[] { -1, 1 }) to.Add((m, at + Vector3.up * .40f + rq * new Vector3(side * .438f, 0, 0), rq, new Vector3(side * 1.2f, 1.2f, 1.2f)));
                }
                int set = s; var name = new GameObject("stand sign").transform; name.SetParent(shows, false); name.localPosition = at + new Vector3(-.15f, 1.0f, 0); UI.Add(new Thing { t = name, r = .01f, col = GearDef.SetCol[s], title = () => GearDef.SetName[set], info = () => { string t = ""; for (int k = 0; k < 3; k++) { int b = Wear.Best(set * 3 + k); t += (b >= 0 ? Hex(Wpn.RarCol[b]) + GearDef.All[set * 3 + k].name + "</color>" : "<color=#8F8778>" + GearDef.All[set * 3 + k].name + "  (not found yet)</color>") + "\n"; } return t + "<size=90%>All three: " + GearDef.SetText[set] + "</size>"; } });
            }
            // relics on the two long tables
            for (int i = 0; i < Relic.All.Length; i++)
            {
                bool own = d.relics.Contains(i); int tb = i < 6 ? 0 : 1, k = tb == 0 ? i : i - 6, n = tb == 0 ? 6 : 5; var p = new Vector3((tb == 0 ? 7.4f : 9.6f) + (k - (n - 1) * .5f) * .33f, .665f, -9.0f + (k % 2 == 0 ? .10f : -.12f)); (own ? B : D).Add((Relic.All[i].mesh, p, Quaternion.Euler(0, k * 13 - 30, 0), Vector3.one * 1.05f)); int id = i; var s = new GameObject("relic sign").transform; s.SetParent(shows, false); s.localPosition = p + Vector3.up * .12f; UI.Add(new Thing { t = s, r = .06f, col = new Color(1, .82f, .3f), title = () => own ? Relic.All[id].name : "???", info = () => own ? Relic.All[id].line : "A relic you have not found yet.\nTry secret rooms and strong chests" });
            }
            // boss trophies on the back wall
            var boss = new[] { (EK.Mossjaw, "OLD MOSSJAW", "crystalheart", 1.9f, 0), (EK.Magmaw, "MAGMAW", "r_fang", 1.5f, 1), (EK.Widow, "VELVET WIDOW", "r_eye", 1.7f, 1), (EK.King, "MANDRILL KING", "h_crown", 1.5f, 0) }; for (int i = 0; i < 4; i++)
            {
                var (kind, nm, mesh, sc, set) = boss[i]; int n = d.kindKills[(int)kind]; var p = new Vector3((new[] { -4.4f, -3.05f, 3.05f, 4.4f })[i], 2.85f, World.Z0 + .06f); G.Add(("trophy", p, Quaternion.identity, Vector3.one)); (set == 1 ? n > 0 ? B : D : n > 0 ? A : C).Add((mesh, p + new Vector3(0, .05f, .20f), Quaternion.Euler(-8, 0, 0), Vector3.one * sc)); var t = UI.Text(shows, n > 0 ? nm + "\n<size=80%><color=#FFD98A>beaten " + n + (n == 1 ? " time" : " times") : "???\n<size=80%><color=#A79C8C>not beaten yet", .85f, Color.white, 1.3f); t.transform.localPosition = p + new Vector3(0, -.62f, .08f); t.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }
            World.Show(shows, "trophy boards", World.hallM, G); World.Show(shows, "items", items, A); World.Show(shows, "gear", gear, B); World.Show(shows, "stone copies", dark, C); World.Show(shows, "stone copies", World.dark2M, D);
            // the place of honour
            kingBanana = null; if (d.wins > 0) { kingBanana = U.Go("golden banana", shows, Res.Mesh("i_golden"), Res.Char("Items")).transform; kingBanana.localPosition = new Vector3(0, 1.0f, -6.6f); kingBanana.localScale = Vector3.one * 3.4f; } var h = UI.Text(shows, d.wins > 0 ? "THE GOLDEN BANANA\n<size=70%>won back " + d.wins + (d.wins == 1 ? " time" : " times") : "THE GOLDEN BANANA BELONGS HERE\n<size=70%>the Mandrill King has it", .8f, new Color(1, .85f, .4f), 1.7f); h.transform.localPosition = new Vector3(0, .52f, -5.72f); h.transform.localRotation = Quaternion.Euler(14, 180, 0);
        }

        // ---------- level and numbers
        static void HeroBoard()
        {
            var b = UI.Board(root, new Vector3(3.35f, .98f, -8.5f), 336, 1.50f, 1.12f, "YOUR BABOON", 8); var s = Save.D; var big = UI.Label(b, "", .95f, new Vector2(-.40f, .315f), Color.white, .66f); var bar = new GameObject("bar").transform; bar.SetParent(b, false); bar.localPosition = new Vector3(-.40f, .165f, -.008f); void Q(string n, float w, Color c, float z) { var m = new Material(Res.Fx("", false, 8)); m.SetColor(P.Color, c); m.SetFloat(P.ZT, 4); var g = U.Go(n, bar, Shapes.Quad, m); g.transform.localPosition = new Vector3(0, 0, z); g.transform.localScale = new Vector3(w, .042f, 1); } Q("back", .62f, new Color(.08f, .06f, .07f), 0); Q("fill", .60f, new Color(1, .78f, .25f), -.003f); var fill = bar.Find("fill"); var xp = UI.Label(b, "", .32f, new Vector2(-.40f, .110f), UI.Cream); var l = UI.Label(b, "", .43f, new Vector2(-.40f, .055f), UI.Cream, .64f, TextAlignmentOptions.TopLeft); l.rectTransform.pivot = new Vector2(.5f, 1); l.lineSpacing = 16; var r = UI.Label(b, "", .41f, new Vector2(.37f, .40f), UI.Cream, .66f, TextAlignmentOptions.TopLeft); r.rectTransform.pivot = new Vector2(.5f, 1); r.lineSpacing = 8; float next = 0; string R(string a, string v) => "<color=#C9B99A>" + a + "</color>  <color=#FFFFFF>" + v + "</color>\n"; string Pc(float v) => "+" + Mathf.RoundToInt(v) + "%";
            UI.Add(new Thing { t = b, r = .01f, tick = dt => { if (Time.time < next && dt < .1f && dt != .01f) return; next = Time.time + .5f; big.text = "LEVEL " + s.level + "\n<size=55%><color=#FFD36B>" + Hero.Title(s.level); float k = Mathf.Clamp01(s.xp / (float)Hero.Need(s.level)); fill.localScale = new Vector3(Mathf.Max(.002f, .60f * k), .030f, 1); fill.localPosition = new Vector3(-.30f * (1 - k), 0, -.003f); xp.text = s.xp + " / " + Hero.Need(s.level) + " XP"; l.text = "<color=#FFD36B>WHAT YOU BRING TO A RUN</color>\n" + R("Health", Mathf.RoundToInt(Me.MaxHp).ToString()) + R("Hit damage", Pc(5 * Me.Up(Upg.Arms) + 100 * Hero.Dmg + Wear.S(Gs.Melee))) + R("Special damage", Pc(5 * Me.Up(Upg.Arms) + 100 * Hero.Dmg + Wear.S(Gs.Power))) + R("Protection", Mathf.RoundToInt(Wear.S(Gs.Armor)) + "%") + R("Bananas", Pc(10 * Me.Up(Upg.Luck) + Wear.S(Gs.Banana) + 100 * Relic.Bananas)) + R("Critical hits", Pc(Wear.S(Gs.Crit) + 5)); r.text = "<color=#FFD36B>YOUR STORY SO FAR</color>\n" + R("Runs", s.runs + "") + R("Wins", s.wins + "") + R("Best floor", s.bestFloor + "") + (s.bestTime > 0 ? R("Fastest win", U.Time(s.bestTime)) : "") + R("Enemies beaten", s.kills + "") + R("Bosses beaten", s.bossKills + "") + R("Best combo", s.bestCombo + "") + R("Parries", s.parries + "") + R("Thieves caught", s.thieves + "") + R("Bananas found", s.bananasTotal + "") + R("Relics", s.relics.Count + " of " + Relic.All.Length) + R("Kinds of armor", s.seenGear.Count + " of " + GearDef.All.Length) + R("Friends", s.friends.list.Count + "") + R("Time played", U.Time(s.playTime)); } });
        }

        // ---------- the armoury
        static int slot, page, pick; const int PerPage = 6;
        static void Armoury()
        {
            var b = UI.Board(root, new Vector3(7.9f, .84f, 9.6f), 265, 1.62f, .98f, "ARMOURY", 8); var s = Save.D; slot = 0; page = 0; pick = 0; var mine = new List<int>(); void Fill() { mine.Clear(); foreach (int v in s.gear) if (Gear.Of(v).D.slot == slot) mine.Add(v); mine.Sort((x, y) => Gear.Of(y).Score.CompareTo(Gear.Of(x).Score)); page = Mathf.Clamp(page, 0, Mathf.Max(0, (mine.Count - 1) / PerPage)); if (pick != 0 && pick != s.worn[slot] && !mine.Contains(pick)) pick = 0; if (pick == 0) pick = s.worn[slot] != 0 ? s.worn[slot] : mine.Count > 0 ? mine[0] : 0; } Fill();
            for (int i = 0; i < 4; i++) { int k = i; var t = Big(b, new Vector2(-.585f + i * .39f, .335f), .375f, .115f, "", UI.Grey, () => { slot = k; page = 0; pick = 0; Fill(); }, .27f); t.text = () => { t.Color_(slot == k ? UI.Gold : UI.Blue); int v = s.worn[k]; return "<size=80%>" + GearDef.SlotName[k] + "</size>\n" + (v == 0 ? "empty" : Gear.Of(v).D.name); }; }
            var rows = new List<Btn>(); for (int i = 0; i < PerPage; i++) { int k = i; var q = Big(b, new Vector2(-.46f, .215f - i * .083f), .62f, .076f, "", UI.Grey, () => { int n = page * PerPage + k; if (n < mine.Count) pick = mine[n]; }, .27f); rows.Add(q); }
            var none = UI.Label(b, "", .36f, new Vector2(-.46f, .04f), UI.Cream, .58f); var inf = UI.Label(b, "", .35f, new Vector2(.36f, .245f), Color.white, .78f, TextAlignmentOptions.Top); inf.rectTransform.pivot = new Vector2(.5f, 1); inf.lineSpacing = 4;
            var a0 = Big(b, new Vector2(-.66f, -.315f), .20f, .078f, "<", UI.Wood, () => { page--; Fill(); }, .4f); a0.can = () => page > 0; var a1 = Big(b, new Vector2(-.26f, -.315f), .20f, .078f, ">", UI.Wood, () => { page++; Fill(); }, .4f); a1.can = () => (page + 1) * PerPage < mine.Count; var pg = UI.Label(b, "", .25f, new Vector2(-.46f, -.315f), UI.Cream);
            var wear = Big(b, new Vector2(.17f, -.315f), .36f, .10f, "", UI.Green, () => { if (pick == 0) return; if (s.worn[slot] == pick) { Wear.Off(slot); Snd.Ui("grab"); } else { Wear.On(pick); Snd.Play("armor", b.position, 1); HUD.Pulse(Gear.Of(pick).Col, .4f); } Dress(); Fill(); Feat.Check(); }, .32f); wear.can = () => pick != 0; wear.text = () => pick != 0 && s.worn[slot] == pick ? "TAKE OFF" : "WEAR IT"; bool sure = false; int surefor = 0;
            var scrap = Big(b, new Vector2(.56f, -.315f), .36f, .10f, "", UI.Red, () => { if (pick == 0 || s.worn[slot] == pick) return; if (!sure || surefor != pick) { sure = true; surefor = pick; return; } sure = false; Wear.Scrap(pick); pick = 0; Fill(); }, .28f); scrap.can = () => pick != 0 && s.worn[slot] != pick; scrap.text = () => pick == 0 || s.worn[slot] == pick ? "MELT DOWN" : sure && surefor == pick ? "REALLY?" : "MELT FOR " + Gear.Of(pick).Scrap + " GOLDEN";
            var tot = UI.Label(b, "", .30f, new Vector2(0, -.425f), new Color(.75f, 1, .65f), 1.55f); int seen = -1; UI.Add(new Thing { t = b, r = .01f, tick = dt => { if (seen != s.gear.Count) { seen = s.gear.Count; Fill(); } for (int i = 0; i < rows.Count; i++) { int n = page * PerPage + i; bool on = n < mine.Count; if (rows[i].t.gameObject.activeSelf != on) rows[i].t.gameObject.SetActive(on); if (!on) continue; var g = Gear.Of(mine[n]); string t = g.D.name + "  <size=80%>" + Wpn.RarName[g.rar]; if (rows[i].label.text != t) rows[i].label.text = t; rows[i].Color_((pick == mine[n] ? Color.Lerp(g.Col, Color.white, .1f) : g.Col * .62f).A(1)); }
                string e = mine.Count > 0 ? "" : "No spare " + GearDef.SlotName[slot].ToLower() + " yet.\nChests, elites and bosses drop armor."; if (none.text != e) none.text = e; string p = mine.Count > PerPage ? page + 1 + " / " + ((mine.Count - 1) / PerPage + 1) : ""; if (pg.text != p) pg.text = p; string q = ""; if (pick != 0) { var g = Gear.Of(pick); q = "<size=130%>" + Hex(g.Col) + g.D.name + "</color></size>\n" + g.Head + (s.worn[slot] == pick ? "  <color=#8BE36B>you are wearing this</color>" : "") + "\n" + g.Lines; } if (inf.text != q) inf.text = q; string w = "Protection " + Mathf.RoundToInt(Wear.S(Gs.Armor)) + "%   Health +" + Mathf.RoundToInt(Wear.S(Gs.Health)) + "   Hits +" + Mathf.RoundToInt(Wear.S(Gs.Melee)) + "%   Specials +" + Mathf.RoundToInt(Wear.S(Gs.Power)) + "%   Bananas +" + Mathf.RoundToInt(Wear.S(Gs.Banana)) + "%"; if (tot.text != w) tot.text = w; } });
        }

        // ---------- the regulars
        static readonly (string name, Vector3 at, float yaw, int fur, int hat, int set, int parts, string[] say)[] folk = {
            ("Kiki", new Vector3(-8.35f, 0, -6.35f), 40, 2, 1, -1, 0, new[] { "Swing your arms, push the floor behind you!", "I once climbed that tower for a banana.", "Vines, ivy, walls... everything is a ladder." }),
            ("Old Rafi", new Vector3(-8.7f, 0, 5.0f), 75, 4, 0, 1, 7, new[] { "Each portal is a different world.", "Beat a boss and a new portal wakes up.", "The Frozen Palace waits at the very end." }),
            ("Tango", new Vector3(8.7f, 0, 11.35f), 200, 6, 0, 3, 7, new[] { "Three pieces of one set give you a bonus!", "Elites carry the good armor.", "This? Forged in lava. Itches a little." }),
            ("Zuzu", new Vector3(5.6f, 0, -7.4f), 150, 7, 5, -1, 0, new[] { "Eleven relics. I found... none.", "Cracked walls hide secret rooms. Bonk them!", "Banana Thieves run fast. Throw something!" }),
            ("Bibi", new Vector3(-6.35f, 0, 9.6f), 120, 8, 0, 4, 5, new[] { "Raise both hands and smash the floor!", "Hit them when they glint. That's a parry.", "Grab a pot and throw it. Very healthy." }) };
        static void Folk()
        {
            foreach (var f in folk) { var w = new int[4]; for (int k = 0; k < 3; k++) if (f.set >= 0 && (f.parts & 1 << k) != 0) w[k] = new Gear { id = f.set * 3 + k, rar = 3 }.Pack; var n = Npc.Add(root, f.at, f.yaw, f.fur, f.hat, f.name).Set(f.fur, f.hat, w); n.say = f.say; }
        }
        static void Title() { var s = UI.Text(root, "BABOON BELOW", 4.6f, new Color(1, .82f, .35f)); s.transform.localPosition = new Vector3(0, 5.72f, 12.6f); var s2 = UI.Text(root, "Win back the Golden Banana", 1.7f, new Color(1, .95f, .85f)); s2.transform.localPosition = new Vector3(0, 5.22f, 12.6f); }
        static void Sounds() { foreach (float s in new[] { -3.3f, 3.3f }) Snd.Loop(root, "l_fire", new Vector3(s, 1, 5), .55f, 7); Snd.Loop(root, "l_fire", new Vector3(11.1f, .8f, 2.75f), .7f, 7); Snd.Loop(root, "l_fire", new Vector3(-11.4f, .8f, -4.6f), .6f, 6); for (int i = 0; i < 3; i++) if (Open_(i)) Snd.Loop(root, "l_portal", World.PortalAt(i) + Vector3.up * 2, .5f, 7); Snd.Loop(root, "l_portal", new Vector3(0, 1.6f, 13.2f), .5f, 8); }

        static void LobbyTick(float dt)
        {
            Displays(); PortalTick(dt); if (kingBanana) { kingBanana.localRotation = Quaternion.Euler(12, Time.time * 40, 0); kingBanana.localPosition = new Vector3(0, 1.0f + Mathf.Sin(Time.time * 1.6f) * .04f, -6.6f); if (U.P(dt * 6)) Fx.Emit(Fx.T.Star, kingBanana.position + UnityEngine.Random.insideUnitSphere * .35f, Vector3.up * .2f, .10f, .8f, new Color(1, .85f, .35f)); }
            // dust dancing in the light that falls through the windows
            if (World.beams.Count > 0 && U.P(dt * 12)) { var (a, c) = World.beams[UnityEngine.Random.Range(0, World.beams.Count)]; var p = Vector3.Lerp(a, c, U.R(.25f, .95f)) + UnityEngine.Random.insideUnitSphere * .7f; if ((p - Rig.I.head).sqrMagnitude < 90) Fx.Emit(Fx.T.Glow, p, new Vector3(U.R(-.06f, .06f), U.R(-.08f, .04f), U.R(-.06f, .06f)), U.R(.012f, .03f), 3.5f, new Color(1, .88f, .62f, .8f)); }
        }
    }
}
