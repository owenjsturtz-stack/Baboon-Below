using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The owner's menu: a board in your left hand that you press with your right hand. Nobody else can open it.</summary>
    public static class Mod
    {
        const float W = .43f, H = .50f; static Transform hold, face; static string page = "home", key = ""; static Player who; static Owner.Seen gone; static Bans.Entry entry; static int why, first; static bool sure, was; static float keyAt; static TextMeshPro foot;
        public static bool On => face; /// <summary>The hand that holds the board does not press it.</summary>
        public static Transform Held => hold;
        static readonly Color frame = new Color(.95f, .70f, .16f), back = new Color(.13f, .08f, .17f), gold = new Color(1, .84f, .36f);
        public static void Close() { if (hold) U.Kill(hold.gameObject); else if (face && UI.panel && face.IsChildOf(UI.panel)) UI.Close(); hold = face = null; page = "home"; sure = false; key = ""; }
        public static void Open(string p = "home")
        {
            if (!Owner.Is) return; Close(); page = p; first = 0; sure = false; Transform parent; if (Inp.mode == Inp.Mode.Desktop || flat) parent = UI.Open("", W + .06f, H + .06f, null, .58f); else { hold = new GameObject("owner menu").transform; hold.SetParent(Main.I.transform, false); parent = hold; UI.Slab(hold, new Vector3(0, -H * .5f - .055f, .012f), .030f, .13f, frame, .024f); }
            UI.Slab(parent, new Vector3(0, 0, .022f), W + .03f, H + .03f, frame, .022f); UI.Slab(parent, new Vector3(0, 0, .010f), W, H, back, .020f); face = new GameObject("face").transform; face.SetParent(parent, false); if (hold) Place(1); Snd.Ui("rune", .5f, 1.2f); Draw();
        }
        static void Place(float k)
        {
            var h = Rig.I.hands[0]; var eye = Rig.I.camT.position; var p = h.pos + Vector3.up * (H * .5f + .115f) + (h.pos - eye).Flat().normalized * .02f; var r = Quaternion.LookRotation(p - eye); hold.position = p; hold.rotation = k >= 1 ? r : Quaternion.Slerp(hold.rotation, r, k);
        }
        public static void Tick(float dt)
        {
            bool x = Inp.L.a; if (x && !was && Owner.Is && Run.phase != Phase.Loading && (!UI.PanelOpen || On && !hold)) { if (On) { Close(); Snd.Ui("click", .5f); } else Open(); } was = x; if (!On) return; if (!Owner.Is || Run.phase == Phase.Loading) { Close(); return; } if (hold) { Place(U.Damp(18, dt)); if (hold.gameObject.activeSelf == UI.PanelOpen) hold.gameObject.SetActive(!UI.PanelOpen); }
            if (who != null && Player.Get(who.id) != who) { gone = Owner.met.Find(m => m.uid == who.uid); who = null; if (page == "player" || page == "ban" && gone == null) page = "players"; }
            if (Time.unscaledTime < keyAt) return; keyAt = Time.unscaledTime + .1f; string k = Key(); if (k != key) Draw(); if (foot && page == "bans") { string s = Bans.state; if (foot.text != s) foot.text = s; }
        }
        static string Key() { string k = page + first + sure + why + "/" + Owner.changes + "/" + Bans.changes + "/" + Staff.changes + "/" + (int)Net.role + Owner.moon; foreach (var p in Player.All) k += "," + p.id + p.name + p.knows; return k; }

        // ---------- drawing
        static void Clear() { for (int i = face.childCount - 1; i >= 0; i--) { var c = face.GetChild(i).gameObject; c.SetActive(false); U.Kill(c); } foot = null; }
        static Btn B(float col, float row, string s, Color c, Action a, bool wide = false, float size = .27f) => new Btn(face, new Vector3(wide ? 0 : (col - .5f) * .203f, H * .5f - .105f - row * .064f, -.012f), wide ? .396f : .193f, .056f, s, c, () => { a(); key = ""; keyAt = 0; }, size);
        static Btn Switch(float col, float row, string s, Func<bool> on, Action a) => B(col, row, s + (on() ? "  ON" : "  OFF"), on() ? UI.Green : UI.Grey, a, false, .25f);
        static TextMeshPro Say(string s, float row, Color c, float size = .24f) => UI.Label(face, s, size, new Vector2(0, H * .5f - .105f - row * .064f), c, W * .92f);
        static void To(string p) { page = p; first = 0; sure = false; }
        static int pick;
        /// <summary>The list of all moderators, each with a button that takes the powers away.</summary>
        static void Mods() { Head("MODERATORS"); for (int i = 0; i < Staff.Rooms; i++) { int k = i; bool on = Staff.Claimed(i); B(0, i, on ? Staff.Sign(i) : "ROOM " + (i + 1) + ": free", on ? UI.Blue : UI.Grey, () => { }, false, .24f); if (on) B(1, i, "UNMOD", UI.Red, () => { pick = k; To("unmod"); }); } Back("home"); Shut(); }
        static void Unmod() { if (!Staff.Claimed(pick)) { To("mods"); Mods(); return; } Head("UNMOD " + Staff.Sign(pick).ToUpper() + "?"); B(0, .5f, "UNMOD AND UNDO THEIR BANS", UI.Red, () => { To("mods"); StaffUi.Unmod(pick, true); }, true, .24f); B(0, 1.6f, "UNMOD, KEEP THEIR BANS", UI.Red, () => { To("mods"); StaffUi.Unmod(pick, false); }, true, .24f); B(0, 3.0f, "NO", UI.Green, () => To("mods"), true); Shut(); }
        static void Back(string p) => B(0, 5.55f, "BACK", UI.Wood, () => To(p)); static void Shut(float col = 1) => B(col, 5.55f, "CLOSE", UI.Wood, Close);
        static void Head(string s) { var t = UI.Label(face, s, .44f, new Vector2(0, H * .5f - .038f), gold, 0); PartyUi.Fit(t, W * .94f); }
        static int Others { get { int n = 0; foreach (var p in Player.All) if (!p.local) n++; return n; } }
        static readonly (string s, long t)[] times = { ("1 HOUR", 3600), ("1 DAY", 86400), ("1 WEEK", 604800), ("FOREVER", 0) };
        static void Draw()
        {
            key = Key(); Clear(); switch (page)
            {
                case "players": Players(); break; case "player": One(); break; case "ban": Ban(); break; case "powers": Powers(); break; case "fun": Fun(); break; case "say": Lines(); break; case "bans": List(); break; case "mods": Mods(); break; case "unmod": Unmod(); break; case "entry": Lift(); break;
                default:
                    {
                        Head("OWNER MENU"); int n = Bans.Shown().Count; B(0, 4f, "MODERATORS", UI.Blue, () => To("mods"), true); B(0, 0, "PLAYERS (" + Others + ")", UI.Blue, () => To("players")); B(1, 0, "MY POWERS", UI.Purple, () => To("powers")); B(0, 1, "FUN STUFF", UI.Green, () => To("fun")); B(1, 1, "SAY SOMETHING", UI.Green, () => To("say")); B(0, 2, "BANS (" + n + ")", UI.Red, () => To("bans")); B(1, 2, Owner.Hammer ? "HAMMER AWAY" : "BAN HAMMER", Owner.Hammer ? UI.Gold : UI.Red, () => Owner.Hammer = !Owner.Hammer);
                        var r = B(0, 3, "MY OWNER ROOM", UI.Gold, () => { Close(); OwnerRoom.Go(); }, true); r.can = () => Run.phase == Phase.Camp; Say(Net.Online ? "Everybody in this game sees\nthat you are the real owner" : "To use this with others,\nopen a game at the Code Machine", 4.80f, UI.Cream, .215f); Shut(); break;
                    }
            }
        }
        static void Players()
        {
            Head("PLAYERS"); float y = 0; foreach (var q in Player.All) { if (q.local) continue; var p = q; B(0, y++, p.name + "  <size=75%>level " + p.level + (p.id == 0 ? ", host" : ""), UI.Blue, () => { who = p; gone = null; To("player"); }, true); } if (y == 0) { Say("Nobody else is here right now", y, UI.Cream); y++; }
            var l = Owner.met.FindAll(m => !Player.All.Exists(p => p.uid == m.uid)); if (l.Count > 0 && y < 4) { Say("MET BEFORE", y - .12f, gold, .22f); y += .62f; int n = Mathf.Max(1, Mathf.FloorToInt(5.1f - y)); first = Mathf.Clamp(first, 0, Mathf.Max(0, (l.Count - 1) / n * n)); for (int i = first; i < l.Count && i < first + n; i++) { var m = l[i]; B(0, y++, m.name + "  <size=75%>" + Ago(m.at) + (Bans.Of(m.uid) != null ? ", banned" : ""), UI.Grey, () => { who = null; gone = m; why = 0; To("ban"); }, true); } if (l.Count > n) B(1, 5.55f, "MORE", UI.Wood, () => first = first + n >= l.Count ? 0 : first + n); else Shut(); } else Shut(); Back("home");
        }
        static string Ago(long at) { long s = Math.Max(0, Bans.Now - at); return s < 3600 ? s / 60 + " min ago" : s < 86400 ? s / 3600 + " h ago" : s / 86400 + (s < 172800 ? " day ago" : " days ago"); }
        static void One()
        {
            if (who == null) { To("players"); Players(); return; } var p = who; Head(p.name.ToUpper()); bool ok = p.knows; Func<bool> can = () => p.knows; void C(float col, float row, string s, Color c, Action a) { var b = B(col, row, s, c, a); b.can = can; }
            B(0, 0, "GO THERE", UI.Blue, () => Owner.GoTo(p)); C(1, 0, "BRING HERE", UI.Blue, () => Owner.Do(Owner.Cmd.Bring, p.id)); C(0, 1, p.iceTill > Time.time ? "LET GO" : "FREEZE 10 SEC", new Color(.25f, .55f, .75f), () => Owner.Do(Owner.Cmd.Freeze, p.id, p.iceTill > Time.time ? 0 : 10)); C(1, 1, "BOING!", UI.Green, () => Owner.Do(Owner.Cmd.Bounce, p.id, 9)); C(0, 2, "GIVE 5 GOLDEN", UI.Gold, () => Owner.Do(Owner.Cmd.Gift, p.id, 5));
            var k = B(1, 2, p.id == 0 ? "IS THE HOST" : sure ? "REALLY?" : "SEND HOME", UI.Red, () => { if (!sure) { sure = true; return; } sure = false; Owner.Do(Owner.Cmd.Kick, p.id); To("players"); }); k.can = () => p.id != 0 && (p.knows || Net.IsHost); B(0, 3, "BAN " + p.name.ToUpper() + "...", UI.Red, () => { gone = null; why = 0; To("ban"); }, true); if (!ok) Say("One moment, this player's game is checking you...", 4.2f, UI.Cream, .22f); Back("players"); Shut();
        }
        /// <summary>Asks how long a ban should be. The hammer opens this too.</summary>
        public static void AskBan(Player p) { if (!Owner.Is || p == null || p.local) return; if (!On) Open(); who = p; gone = null; why = 0; To("ban"); key = ""; }
        static string BanName => who != null ? who.name : gone != null ? gone.name : "?";
        static void Ban()
        {
            Head("BAN " + BanName.ToUpper() + "?"); B(0, 0, "REASON: " + Bans.Why[why].ToUpper(), UI.Purple, () => why = (why + 1) % Bans.Why.Length, true); for (int i = 0; i < 4; i++) { var t = times[i]; B(i % 2, 1 + i / 2, t.s, UI.Red, () => { string uid = who != null ? who.uid : gone?.uid, n = BanName; Bans.Ban(uid, n, t.t, why); Snd.Ui("thunder", .6f); UI.Toast("BANNED!", n + "  -  " + t.s.ToLower(), 3.5f, new Color(1, .45f, .35f)); Fx.Burst(Fx.T.Star, Rig.I.head + Rig.I.Flat * .9f, 14, 2, .2f, .7f, new Color(1, .5f, .3f)); To("bans"); }); }
            B(0, 3, "JUST KIDDING", UI.Green, () => To(who != null ? "player" : "players"), true); Say("Banned players can still play alone.\nYou can take a ban back under BANS.", 4.25f, UI.Cream, .215f); Shut();
        }
        static void Powers()
        {
            Head("MY POWERS"); Switch(0, 0, "FLY", () => Owner.fly, () => { Owner.fly = !Owner.fly; if (Owner.fly) UI.Toast("FLYING", Inp.mode == Inp.Mode.Desktop ? "Hold Space to fly where you look" : "Hold A to fly where you look", 3, gold); }); Switch(1, 0, "SUPER SPEED", () => Owner.fast, () => Owner.fast = !Owner.fast); Switch(0, 1, "NO DAMAGE", () => Owner.god, () => Owner.god = !Owner.god); Switch(1, 1, "SUPER STRONG", () => Owner.strong, () => Owner.strong = !Owner.strong);
            Switch(0, 2, "AIR STEPS", () => Owner.steps, () => { Owner.steps = !Owner.steps; if (Owner.steps) UI.Toast("AIR STEPS", "Hold a trigger to make a step under that hand", 3.5f, gold); }); Switch(1, 2, "MY CROWN", () => Owner.crown, () => Owner.Crown(!Owner.crown)); B(0, 3, "+25 GOLDEN BANANAS", UI.Gold, () => Owner.Do(Owner.Cmd.Gift, Net.me, 25), true); B(0, 4, sure ? "REALLY? YOU NEED YOUR CODE TO COME BACK" : "LOG OUT ON THIS DEVICE", UI.Red, () => { if (!sure) { sure = true; return; } Owner.LogOut(); }, true, .22f); if (!face) return; Back("home"); Shut();
        }
        static void Fun()
        {
            Head("FUN STUFF"); B(0, 0, "BANANA RAIN", UI.Gold, () => Owner.Do(Owner.Cmd.Rain)); B(1, 0, "FIREWORKS", UI.Purple, () => Owner.Do(Owner.Cmd.Works)); B(0, 1, "HEAL EVERYBODY", UI.Green, () => Owner.Do(Owner.Cmd.Heal)); B(1, 1, Owner.moon ? "NORMAL GRAVITY" : "MOON GRAVITY", UI.Blue, () => Owner.Do(Owner.Cmd.Moon, 255, Owner.moon ? 0 : 1)); B(0, 2, "5 GOLDEN FOR ALL", UI.Gold, () => Owner.Do(Owner.Cmd.Gift, 255, 5)); B(1, 2, "EVERYBODY BOING", UI.Green, () => Owner.Do(Owner.Cmd.Bounce, 255, 9));
            var c = B(0, 3, "BEAT ALL ENEMIES HERE", UI.Red, () => { int n = Owner.Clear_(); UI.Toast(n > 0 ? "BANNED!" : "NO ENEMIES HERE", n > 0 ? n + (n == 1 ? " enemy" : " enemies") : "", 2, new Color(1, .5f, .4f)); }, true); c.can = () => Run.phase == Phase.Dungeon; Back("home"); Shut();
        }
        static void Lines() { Head("SAY SOMETHING"); for (int i = 0; i < Owner.Lines.Length; i++) { int k = i; B(0, i * .88f, Owner.Lines[i].a, UI.Blue, () => Owner.Do(Owner.Cmd.Say, 255, k), true); } Back("home"); Shut(); }
        static void List()
        {
            Head("BANS"); var l = Bans.Shown(); if (l.Count == 0) Say("Nobody is banned.", .5f, UI.Cream); first = Mathf.Clamp(first, 0, Mathf.Max(0, (l.Count - 1) / 4 * 4)); for (int i = first; i < l.Count && i < first + 4; i++) { var e = l[i]; B(0, i - first, Bans.Name(e) + "  <size=75%>" + Bans.Until(e), UI.Red, () => { entry = e; To("entry"); }, true); } foot = Say(Bans.state, 4.35f, gold, .22f); if (l.Count > 4) B(1, 5.55f, "MORE", UI.Wood, () => first = first + 4 >= l.Count ? 0 : first + 4); else Shut(); Back("home");
        }
        static void Lift()
        {
            var e = entry; if (e == null) { To("bans"); List(); return; } Head(Bans.Name(e).ToUpper()); Say("Banned " + Bans.Until(e) + "\nfor " + Bans.Why[Mathf.Clamp(e.why, 0, Bans.Why.Length - 1)] + (e.by < 0 ? "" : "\nby the moderator " + Staff.Sign(e.by)), .5f, UI.Cream, .30f); B(0, 2, "TAKE THE BAN BACK", UI.Green, () => { UI.Toast("UNBANNED", Bans.Name(e) + " may play online again", 3, new Color(.6f, 1, .7f)); Bans.Lift(e); entry = null; To("bans"); }, true); Back("bans"); Shut();
        }
        /// <summary>Only for the test robot.</summary>
        internal static bool flat; internal static void Test(string p, Player t = null) { if (t != null) { who = t; gone = null; } To(p); key = ""; }
    }

    /// <summary>Only the owner can hold it. When it really hits a player, the menu asks how long the ban should be.</summary>
    public static class BanHammer
    {
        public static readonly WeaponDef Def = new WeaponDef { k = WK.Hammer, name = "Ban Hammer", mesh = "w_ban", dmg = 420, tip = .60f, from = .34f, rad = .15f, wide = .19f, knock = 3.2f, min = 1.8f, cd = .4f, special = "Banquake", what = "Everybody around you flies away", col = new Color(1, .55f, .2f), set = "Owner" };
        static readonly Wpn W = new Wpn(WK.Hammer, 5); static Wpn before = new Wpn(WK.Club); static Vector3 last; static float askAt; static bool has; public static int Spare(int pack) => (pack >> 4 & 7) == 5 ? before.Pack : pack;
        public static void Take(bool on)
        {
            if (Arms.I == null) return; var a = Arms.I.arm[1]; a.thrown = false; if (on) { if (a.W.rar != 5) before = a.W; a.W = W; a.charge = 1; Snd.Play("thunder", a.h.pos, .7f, 1.2f); Snd.Play("armor", a.h.pos, .8f, .8f); Fx.Burst(Fx.T.Star, a.h.pos, 16, 2, .2f, .7f, Def.col); UI.Toast("THE BAN HAMMER", Inp.mode == Inp.Mode.Desktop ? "Left click to swing it" : "Hold grip with your right hand and hit somebody, or throw it", 3.5f, new Color(1, .6f, .25f)); Inp.Buzz(1, 1, .3f); }
            else { if (a.W.rar == 5) a.W = before; if (Me.back.rar == 5) Me.back = new Wpn(WK.Fist); Snd.Play("poof", a.h.pos, .7f); }
        }
        public static void Tick(float dt)
        {
            if (!Owner.Hammer || Arms.I == null || Run.phase == Phase.Loading) { has = false; return; } var a = Arms.I.arm[1]; if (a.W.rar != 5) { before = a.W; a.W = W; }
            if (!a.Drawn || dt <= 0) { has = false; return; } var r = a.AimRot; var tip = WeaponView.At(a.h.pos, a.h.rot, WK.Hammer, 1) + r * Vector3.forward * (.52f * Arms.Size); var v = (tip - last) / dt; bool ok = has && (tip - last).sqrMagnitude < 4; last = tip; has = true; if (!ok || Time.unscaledTime < askAt) return; float sp = (v - Rig.I.vel).magnitude; if (sp < 2.4f) return;
            foreach (var p in Player.All) if (!p.local && Near(p, tip)) { Bonk(p, tip); return; } OwnerRoom.Bonk(tip, v, sp);
        }
        /// <summary>Throwing it at somebody counts too.</summary>
        public static void Fly(Vector3 a, Vector3 b, Vector3 v) { if (!Owner.Hammer || Time.unscaledTime < askAt) return; foreach (var p in Player.All) if (!p.local && Near(p, U.SegClosest(a, b, p.Chest))) { Bonk(p, p.Chest); return; } OwnerRoom.Bonk(b, v, v.magnitude); }
        static bool Near(Player p, Vector3 at) => (U.SegClosest(p.head + Vector3.up * .08f, p.head + Vector3.down * .45f, at) - at).sqrMagnitude < .36f * .36f;
        static void Bonk(Player p, Vector3 at) { askAt = Time.unscaledTime + 2.5f; Boom(at); Owner.Do(Owner.Cmd.Bounce, p.id, 5); Mod.AskBan(p); }
        public static void Boom(Vector3 at) { Snd.Play("crit", at, 1); Snd.Play("slam", at, .8f, 1.2f); Fx.Emit(Fx.T.Star, at, Vector3.zero, 1.3f, .25f, Color.white); Fx.Burst(Fx.T.Star, at, 14, 3, .25f, .7f, Def.col); Fx.Number(at + Vector3.up * .3f, "BONK!", new Color(1, .75f, .2f), 2); Look.AddFlash(at, Def.col.Mul(2), 4, .25f); Effects.Send(0, at, new Vector3(1.6f, 0, 0), Def.col); Inp.Buzz(1, 1, .25f); }
    }

    /// <summary>An owner power: hold a trigger and a glowing step appears under that hand.</summary>
    public static class AirSteps
    {
        static readonly Transform[] t = new Transform[2]; static readonly bool[] was = new bool[2];
        public static void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                var h = Rig.I.hands[i]; bool on = Owner.Steps && h.trig && !UI.HoldsItem(i) && !UI.PanelOpen && Run.phase != Phase.Loading; if (on && !was[i])
                {
                    if (!t[i]) { t[i] = new GameObject("air step").transform; t[i].SetParent(Main.I.transform, false); U.Box(t[i], Vector3.zero, new Vector3(.42f, .03f, .42f), K.World, "step"); var g = U.Go("glow", t[i], Shapes.RoundBox(new Vector3(.21f, .014f, .21f), .012f), Res.Flat(new Color(.95f, .70f, .16f), .8f)); var r = U.Go("ring", t[i], Shapes.Disc, new Material(Res.Fx("fx_ring", true))).transform; r.localPosition = Vector3.up * .02f; r.localScale = Vector3.one * .62f; r.GetComponent<Renderer>().sharedMaterial.SetColor(P.Color, new Color(1, .85f, .4f, .9f)); }
                    t[i].gameObject.SetActive(true); t[i].position = h.pos + Vector3.down * (Rig.HandR + .024f); Physics.SyncTransforms(); Snd.Play("rune", h.pos, .35f, 1.6f); Fx.Burst(Fx.T.Glow, h.pos, 5, .8f, .06f, .4f, new Color(1, .85f, .4f));
                }
                was[i] = on; if (!on && t[i] && t[i].gameObject.activeSelf) { t[i].gameObject.SetActive(false); Physics.SyncTransforms(); }
            }
        }
    }
}
