using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Some floors have something strange going on.</summary>
    public enum Fe { None, GoldenHour, BloodMoon, FeatherFall, LightsOut, Feast, Swarm }
    public static class Events
    {
        static readonly (string name, string what, Color c)[] all = { ("", "", Color.white), ("GOLDEN HOUR", "Bananas are worth double on this floor", new Color(1, .82f, .3f)), ("BLOOD MOON", "Enemies hit harder but drop armor more often", new Color(1, .35f, .3f)), ("FEATHER FALL", "Everything is light. Push off and float", new Color(.6f, .9f, 1)), ("LIGHTS OUT", "The torches are dim, the treasure is better", new Color(.7f, .6f, 1)), ("BANANA FEAST", "Hearts fall out of everybody you beat", new Color(.6f, 1, .5f)), ("THE SWARM", "Twice as many enemies, but they are weaker", new Color(1, .65f, .3f)) };
        public static Fe now; public static Color Col => all[(int)now].c; public static string Name => all[(int)now].name;
        /// <summary>Everyone with the same seed gets the same event.</summary>
        public static void Roll(int seed, int floor) { now = Fe.None; if (floor > 0) { var r = new Rng(seed * 17 + floor * 313 + 9); if (r.P(.42f)) now = (Fe)(1 + r.I(6)); } Apply(); }
        public static void Clear() { now = Fe.None; Apply(); }
        static void Apply() { Look.dim = now == Fe.LightsOut ? .62f : 0; Look.lantern = now == Fe.LightsOut ? 2.4f : 1; Look.haze = now == Fe.BloodMoon ? new Color(.16f, .02f, .02f) : now == Fe.GoldenHour ? new Color(.10f, .07f, .01f) : Color.black; if (Rig.I != null) Rig.I.gravMul = now == Fe.FeatherFall ? .52f : 1; }
        public static void Announce() { if (now == Fe.None) return; UI.Toast(all[(int)now].name, all[(int)now].what, 4.5f, all[(int)now].c); Snd.Play("event", Rig.I.head, .8f); Save.D.events++; Feat.Check(); }
        public static float Bananas => now == Fe.GoldenHour ? 2 : 1; public static float Hurt => now == Fe.BloodMoon ? 1.2f : 1; public static float Luck => now == Fe.LightsOut ? 1.6f : 0; public static float GearLuck => now == Fe.BloodMoon ? 2.4f : 1; public static float Hp => now == Fe.Swarm ? .55f : 1; public static float Crowd => now == Fe.Swarm ? 1.8f : 1; public static float Hearts => now == Fe.Feast ? 5 : 1;
    }

    /// <summary>A lever you really pull with your hand.</summary>
    public sealed class Lever
    {
        public readonly Transform t, arm; public bool locked; public readonly Thing th; readonly Action pulled; readonly bool again; const float Rest = -26; float a = Rest, auto, back; int hand = -1; bool fired; float clickAt = -99;
        public Lever(Transform parent, Vector3 p, float yaw, Room q, string title, Func<string> info, Action pulled, bool again = false, float size = 1)
        {
            this.pulled = pulled; this.again = again; t = new GameObject("lever").transform; t.SetParent(parent, false); t.position = p; t.rotation = Quaternion.Euler(0, yaw, 0); t.localScale = Vector3.one * size; U.Go("base", t, Res.Mesh("lever_base"), Res.Char("Hall")); U.Box(t, Vector3.up * .39f, new Vector3(.42f, .78f, .42f), K.World, "lever"); arm = U.Go("arm", t, Res.Mesh("lever_arm"), Res.Char("Hall")).transform; arm.localPosition = Vector3.up * .80f; arm.localRotation = Quaternion.Euler(a, 0, 0);
            th = UI.Add(new Thing { t = arm, off = Vector3.up * .47f, r = .22f, room = q, tag = "lever", col = new Color(1, .82f, .4f), title = () => title, info = info, can = () => !locked && !fired, use = h => { if ((Inp.mode == Inp.Mode.XR || Tests.hands) && h >= 0 && Rig.I.hands[h].grip) { hand = h; UI.holding[h] = -2; Inp.Buzz(h, .5f, .05f); Snd.Play("grab", arm.position, .7f); } else auto = 1; }, tick = Tick });
        }
        public void Force() { a = 40; fired = true; arm.localRotation = Quaternion.Euler(a, 0, 0); }
        void Tick(float dt)
        {
            float o = a; if (hand >= 0) { var h = Rig.I.hands[hand]; var l = t.InverseTransformPoint(h.pos) - Vector3.up * .80f; if (!h.grip || l.magnitude > .85f || locked) { UI.holding[hand] = 0; hand = -1; } else { a = Mathf.MoveTowards(a, Mathf.Clamp(Mathf.Atan2(l.z, Mathf.Max(.02f, l.y)) * Mathf.Rad2Deg, Rest, 40), dt * 420); if (Mathf.Abs(a - clickAt) > 11) { clickAt = a; Inp.Buzz(hand, .35f, .02f); Snd.Play("tick", arm.position, .35f, .7f); } } }
            else if (auto > 0) { a = Mathf.MoveTowards(a, 40, dt * 260); if (a >= 40) auto = 0; } else if (!fired) a = Mathf.MoveTowards(a, Rest, dt * 200); if (!fired && a > 33) { fired = true; back = Time.time + 1; Snd.Play("lever", arm.position, 1); Fx.Burst(Fx.T.Spark, arm.position, 10, 2, .05f, .4f, new Color(1, .8f, .4f)); if (hand >= 0) Inp.Buzz(hand, 1, .12f); pulled?.Invoke(); }
            if (fired && again && Time.time > back) { a = Mathf.MoveTowards(a, Rest, dt * 120); if (a <= Rest + 1 && hand < 0) fired = false; } else if (fired && hand < 0) a = 40; if (o != a) arm.localRotation = Quaternion.Euler(a, 0, 0);
        }
    }

    public static partial class Rewards
    {
        public static Gear RollGear(float luck, int minRar = 0) => Gear.Roll(Rg, Run.floor, luck + Me.Luck * .6f + Events.Luck, minRar);
        /// <summary>A pillar of light over the really good things, so you can see them from across the room.</summary>
        public static Transform Beam(Transform root, Color c, float strength) { var m = new Material(Res.Fx("fx_glow")); m.SetColor(P.Color, c * strength); var b = U.Go("loot beam", root, Shapes.Quad, m).transform; b.localPosition = Vector3.up * 1.9f; b.localScale = new Vector3(.55f, 4.6f, 1); return b; }
        public static void FaceBeam(Transform b, float pulse) { if (!b) return; var v = (b.position - Rig.I.head).Flat(); if (v.sqrMagnitude > .01f) b.rotation = Quaternion.LookRotation(v); b.localScale = new Vector3(.50f + .08f * Mathf.Sin(Time.time * 2 + pulse), 4.6f, 1); }
        static readonly Vector3[] middle = { new Vector3(0, .755f, 0), new Vector3(0, .40f, 0), new Vector3(-.565f, .45f, 0), new Vector3(0, .02f, 0) }; static readonly float[] showSize = { 1.05f, .92f, 1.25f, 2.0f };
        /// <summary>A piece of armor on a stand. Yours forever once you take it.</summary>
        public static Thing GearStand(Vector3 at, Gear g, Room q)
        {
            if (q == null || !q.root) return null; var d = g.D; var root = new GameObject("armor").transform; root.SetParent(q.root, false); root.position = at; var ped = U.Go("pedestal", root, Res.Mesh("pedestal"), Res.Char("Props")); ped.transform.localScale = new Vector3(.62f, .55f, .62f); var piv = new GameObject("piece").transform; piv.SetParent(root, false); for (int s = 0; s < (d.slot == 2 ? 2 : 1); s++) { var m = U.Go("mesh", piv, Res.Mesh(d.mesh), Res.Char("Gear")).transform; m.localScale = new Vector3(s == 1 ? -1 : 1, 1, 1); m.localPosition = Vector3.Scale(-middle[d.slot], m.localScale) + (d.slot == 2 ? new Vector3(s == 0 ? -.10f : .10f, 0, 0) : Vector3.zero); }
            var gm = new Material(Res.Fx("fx_glow")); gm.SetColor(P.Color, g.Col.A(.7f)); var gl = U.Go("glow", root, Shapes.Disc, gm).transform; gl.localPosition = Vector3.up * .40f; gl.localScale = Vector3.one * .85f; var beam = g.rar >= 2 ? Beam(root, g.Col, .16f + .09f * (g.rar - 2)) : null; if (g.rar >= 3) Snd.Jingle("rare"); else Snd.Play("armor", at, .5f); int slot = d.slot; bool Better() { int w = Save.D.worn[slot]; return w == 0 || g.Score > Gear.Of(w).Score + .01f; } Thing th = null; th = UI.Add(new Thing { t = root, off = Vector3.up * .68f, r = .28f, room = q, tag = "gear", col = g.Col, title = () => d.name, info = () => g.Head + "  " + GearDef.SlotName[slot].ToLower() + "\n" + g.Lines + (Better() ? "\n<color=#B8FFB0>Grab it to put it on</color>" : "\n<color=#FFD36B>Yours is better. Grab it to send it home</color>"), use = h => { if (Time.time - th.bornAt < .4f || th.gone) return; bool b = Better(); if (b) Wear.On(g.Pack); else Wear.Store(g.Pack); Snd.Play("armor", root.position, 1); Snd.Ui("upgrade", .5f); HUD.Pulse(g.Col, .5f); Fx.Burst(Fx.T.Glow, root.position + Vector3.up * .7f, 20, 1.8f, .12f, .6f, g.Col); UI.Toast(d.name.ToUpper(), Wpn.RarName[g.rar] + "  -  " + (b ? "you put it on" : "waits in your armoury"), 2.6f, g.Col); Hero.Add(5 + 6 * g.rar); Feat.Check(); th.gone = true; U.Kill(root.gameObject); } });
            th.tick = dt => { float s = showSize[d.slot] * Mathf.Max(.01f, U.OutBack(th.pop)) * (1 + .1f * th.hover); piv.localPosition = Vector3.up * (.74f + Mathf.Sin(Time.time * 2) * .02f); piv.localRotation = Quaternion.Euler(d.slot == 2 ? 20 : 0, Time.time * 45, 0); piv.localScale = Vector3.one * s; FaceBeam(beam, 0); if (g.rar > 0 && U.P(dt * (2 + 2 * g.rar))) Fx.Emit(g.rar >= 3 ? Fx.T.Star : Fx.T.Glow, root.position + Vector3.up * .6f + UnityEngine.Random.insideUnitSphere * .35f, Vector3.up * .4f, .07f, .9f, g.Col); }; return th;
        }
        /// <summary>One of the eleven relics. Falls back to armor when you have them all.</summary>
        public static void RelicStand(Vector3 at, Room q)
        {
            int id = Relic.Next(Rg); if (id < 0) { GearStand(at, RollGear(2, 2), q); return; } var root = new GameObject("relic").transform; root.SetParent(q.root, false); root.position = at; var ped = U.Go("pedestal", root, Res.Mesh("pedestal"), Res.Char("Props")); ped.transform.localScale = new Vector3(.62f, .55f, .62f); var m = U.Go("relic", root, Res.Mesh(Relic.All[id].mesh), Res.Char("Gear")).transform; var c = new Color(1, .82f, .3f); var beam = Beam(root, c, .34f); Snd.Jingle("rare"); Thing th = null; th = UI.Add(new Thing { t = root, off = Vector3.up * .62f, r = .26f, room = q, tag = "relic", col = c, title = () => Relic.All[id].name, info = () => Relic.All[id].line + "\n<color=#B8FFB0>A relic! Grab it, it stays in the castle forever</color>", use = h => { if (Time.time - th.bornAt < .4f || th.gone) return; th.gone = true; Relic.Take(id); Fx.Burst(Fx.T.Star, root.position + Vector3.up * .7f, 26, 2.2f, .2f, .9f, c); U.Kill(root.gameObject); } });
            th.tick = dt => { m.localPosition = Vector3.up * (.46f + Mathf.Sin(Time.time * 1.7f) * .03f); m.localRotation = Quaternion.Euler(0, Time.time * 40, 0); m.localScale = Vector3.one * 1.9f * Mathf.Max(.01f, U.OutBack(th.pop)); FaceBeam(beam, 1); if (U.P(dt * 7)) Fx.Emit(Fx.T.Star, root.position + Vector3.up * .65f + UnityEngine.Random.insideUnitSphere * .35f, Vector3.up * .35f, .09f, .9f, c); };
        }
    }

    /// <summary>The newer rooms: tower, arena, lever riddle, wishing well, smith and the prisoner.</summary>
    public static partial class Stuff
    {
        sealed class Riddle { public Room q; public readonly List<Lever> lv = new List<Lever>(); public readonly List<Transform> rune = new List<Transform>(); public readonly List<Vector3> at = new List<Vector3>(); public int[] seq; public int done, demo = -1; public float next, lit; public int litI = -1; public bool solved; public TMPro.TextMeshPro txt; }
        static readonly List<Riddle> riddles = new List<Riddle>(); static readonly Dictionary<int, Action> onAct = new Dictionary<int, Action>();
        static readonly Color[] runeCol = { new Color(1, .35f, .3f), new Color(.35f, .75f, 1), new Color(.45f, 1, .45f), new Color(1, .85f, .3f) }; static readonly int[] runeIcon = { 4, 9, 12, 3 };
        /// <summary>Something in a room was used. The host decides, then everybody sees it.</summary>
        static void Do(Room q, int code, int arg = 0) => Net.ToHost(Net.Begin(Ev.Act).B(q.id).B(code).B(arg));
        public static void ReadAct(Buf b)
        {
            int id = b.B(), code = b.B(), arg = b.B(); if (id >= World.rooms.Count) return; var q = World.rooms[id]; if (code < 100) { if (!Net.IsHost) return; if (code == 1 && (q.state != RS.Fresh || Run.InFight)) return; Net.All(Net.Begin(Ev.Act).B(id).B(code + 100).B(arg)); if (code == 1) Run.StartRoom(q); return; }
            switch (code) { case 101: if (onAct.TryGetValue(id, out var a)) a(); break; case 102: Pulled(q, arg); break; case 103: World.Taken(q, arg); break; }
        }
        static GameObject HProp(Room q, string m, Vector3 p, float yaw, float s, Vector3 col = default) { var g = U.Go(m, q.root, Res.Mesh(m), Res.Char("Hall")); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * s; if (col != default) U.Box(g.transform, new Vector3(0, col.y * .5f, 0), col, K.World); return g; }
        static void ClearNew() { riddles.Clear(); onAct.Clear(); }

        static void DressNew(Room q, Rng r, Vector3 f, Vector3 side, float yaw)
        {
            var c = q.c; switch (q.type)
            {
                case RT.Climb: { var top = c; for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++) if (q.map[x, z] == 'C') top = q.TilePos(x, z); Chest(q, top + Vector3.up * 2.4f, yaw, 2.2f, true); break; }
                case RT.Arena: { var lv = new Lever(q.root, c, yaw, q, "ARENA LEVER", () => "Pull it for a very hard fight\nand a very good reward", () => Do(q, 1), false, 1.15f); onAct[q.id] = () => { lv.locked = true; lv.Force(); Snd.Play("roar_king", c, .8f, 1.2f); }; var t = UI.Text(q.root, "THE ARENA", 1.6f, new Color(1, .45f, .35f)); t.transform.position = c + Vector3.up * 2.35f; UI.Add(new Thing { t = t.transform, r = .01f, room = q, tick = dt => { bool on = q.state == RS.Fresh; if (t.enabled != on) t.enabled = on; var v = (t.transform.position - Rig.I.head).Flat(); if (v.sqrMagnitude > .01f) t.transform.rotation = Quaternion.LookRotation(v); } }); foreach (int s in new[] { -1, 1 }) Prop(q, "skulls", World.Local(q, c - f * 9 + side * 2.2f * s), yaw, 1.1f); break; }
                case RT.Levers: MakeRiddle(q, r, f, side, yaw); break; case RT.Well: Well(q, f, yaw); break; case RT.Smith: Smith(q, f, side, yaw); break; case RT.Captive: Captive(q, f, yaw); break;
            }
        }

        // ---------- the lever riddle: watch the lights, then pull in the same order
        static void MakeRiddle(Room q, Rng r, Vector3 f, Vector3 side, float yaw)
        {
            var u = new Riddle { q = q, next = 0 }; int n = Run.floor >= 3 ? 4 : 3, len = Mathf.Min(7, 3 + (Run.floor + 1) / 2); u.seq = new int[len]; for (int i = 0; i < len; i++) { int k = r.I(n); if (i > 0 && k == u.seq[i - 1]) k = (k + 1 + r.I(n - 1)) % n; u.seq[i] = k; } float back = Mathf.Min(Mathf.Abs(f.x) > .5f ? q.HW : q.HH, 6) - 1.5f; for (int i = 0; i < n; i++) { float x = i - (n - 1) * .5f; int id = i; var p = q.c - f * (back - Mathf.Abs(x) * .35f) + side * (x * 1.25f); u.lv.Add(new Lever(q.root, p, yaw, q, "RUNE LEVER", () => "Pull the levers in the order\nthe runes light up", () => Do(q, 2, id), true)); var ic = World.Icon(q.root, runeIcon[i], runeCol[i], .42f).transform; ic.position = p - f * .25f + Vector3.up * 1.75f; ic.rotation = Quaternion.LookRotation(-f); u.rune.Add(ic); u.at.Add(ic.position); }
            var t = UI.Text(q.root, "", 1.3f, new Color(.7f, .9f, 1)); t.transform.position = q.c - f * (back - .1f) + Vector3.up * 2.45f; t.transform.rotation = Quaternion.LookRotation(-f); u.txt = t; riddles.Add(u);
        }
        /// <summary>The lever that comes next. Only the test robot asks.</summary>
        public static Thing Hint(Room q) { var u = riddles.Find(x => x.q == q); return u == null || u.solved || u.demo >= 0 ? null : u.lv[u.seq[u.done]].th; }
        static void Light(Riddle u, int i, bool good = true) { u.litI = i; u.lit = Time.time + .5f; Snd.Play("rune", u.at[i], .9f, 1 + i * .19f, 0); Fx.Burst(Fx.T.Glow, u.at[i], 10, .9f, .16f, .5f, runeCol[i]); }
        static void Pulled(Room q, int i)
        {
            var u = riddles.Find(x => x.q == q); if (u == null || u.solved || i >= u.lv.Count) return; u.demo = -1; if (u.seq[u.done] != i) { u.done = 0; u.next = Time.time + 1.6f; Snd.Ui("deny"); Snd.Play("zap", u.at[i], .8f); Fx.Burst(Fx.T.Spark, u.lv[i].arm.position, 16, 3, .06f, .5f, new Color(1, .4f, .3f)); if (World.cur == q && Player.Me != null) { Player.Me.invul = 0; Player.Me.Hurt(4, u.at[i], 1.4f, null, true); } return; }
            u.done++; Light(u, i); u.next = Time.time + 9; if (u.done < u.seq.Length) return; u.solved = true; foreach (var l in u.lv) l.locked = true; Snd.Jingle("j_clear"); UI.Toast("RIDDLE SOLVED!", "", 2.4f, new Color(.7f, 1, .6f)); Hero.Add(12 + 2 * Run.floor); var f = Rewards.DoorDir(q); Chest(q, World.Free(q, q.c), U.YawOf(f), 1.8f); Fx.Shock(q.c, 2, new Color(.7f, 1, .6f), .5f, .5f);
        }
        static void TickNew(float dt)
        {
            foreach (var u in riddles)
            {
                if (World.cur != u.q) { u.demo = -1; u.next = Mathf.Max(u.next, Time.time + .8f); continue; } string s = u.solved ? "SOLVED!" : u.demo >= 0 ? "WATCH..." : u.done > 0 ? u.done + " / " + u.seq.Length : "YOUR TURN"; if (u.txt && u.txt.text != s) u.txt.text = s; if (!u.solved && Time.time > u.next) { u.done = 0; if (u.demo < 0) u.demo = 0; if (u.demo < u.seq.Length) { Light(u, u.seq[u.demo]); u.demo++; u.next = Time.time + .75f; } else { u.demo = -1; u.next = Time.time + 9; } }
                for (int i = 0; i < u.rune.Count; i++) { bool on = u.solved || u.litI == i && Time.time < u.lit; u.rune[i].localScale = Vector3.one * Mathf.Lerp(u.rune[i].localScale.x, on ? .66f : .34f, dt * 14); }
            }
        }

        // ---------- throw bananas in, hope for the best
        static void Well(Room q, Vector3 f, float yaw)
        {
            var at = q.c - f * .9f; HProp(q, "well", at, yaw, 1, new Vector3(1.3f, .75f, 1.3f)); World.AddLight(q, at + Vector3.up * .9f, new Color(.4f, .8f, 1), 4.5f); int n = 0; int Cost() => Rewards.Price(12 + 8 * n + 2 * Mathf.Min(Run.floor, 12)); var b = new GameObject("wish").transform; b.SetParent(q.root, false); b.position = q.c + f * .55f + Vector3.up * .60f; b.rotation = Quaternion.LookRotation(-f) * Quaternion.Euler(10, 0, 0); var h = UI.Text(b, "WISHING WELL", .62f, new Color(.6f, .9f, 1)); h.transform.localPosition = Vector3.up * .17f; var bt = new Btn(b, Vector3.zero, .62f, .17f, "", UI.Blue, () => { if (Me.bananas < Cost()) return; Me.bananas -= Cost(); n++; Snd.Play("splash", at, .9f); for (int i = 0; i < 14; i++) Fx.Emit(Fx.T.Glow, at + Vector3.up * .8f + U.OnCircle(U.R(0, 6.3f), .3f), Vector3.up * U.R(1.5f, 3.5f), .10f, .8f, new Color(.5f, .85f, 1)); float r = U.Rand - .02f * Me.Luck; var o = World.Free(q, q.c + f * 1.9f + Vector3.Cross(Vector3.up, f) * (n - 2) * 1.2f); if (r < .10f) Rewards.GearStand(o, Rewards.RollGear(2.5f, 1), q); else if (r < .24f) { Loot.Golden(at + Vector3.up, 3); UI.Toast("GOLDEN WISH!", "", 1.6f, new Color(1, .8f, .3f)); } else if (r < .42f) { Me.bonusHp += 12; Player.Me.maxHp = Me.MaxHp; Player.Me.Heal(20); UI.Toast("YOU FEEL BIGGER", "+12 maximum health for this run", 2, new Color(.6f, 1, .6f)); } else if (r < .62f) { Player.Me.Heal(Me.MaxHp * .4f); UI.Toast("REFRESHING!", "", 1.6f, new Color(.6f, 1, .6f)); } else if (r < .80f) { Loot.Bananas(at + Vector3.up, Mathf.RoundToInt(Cost() * 1.9f)); UI.Toast("IT THREW THEM BACK!", "and a few more", 1.8f, new Color(1, .85f, .3f)); } else { UI.Toast("BLUB...", "The well says thank you", 1.8f, new Color(.6f, .8f, 1)); } }, .34f); bt.can = () => n < 4 && Me.bananas >= Cost(); bt.text = () => n >= 4 ? "THE WELL IS FULL" : "MAKE A WISH\n<size=80%>throw in " + Cost() + " bananas";
        }

        // ---------- better weapons for bananas
        static void Smith(Room q, Vector3 f, Vector3 side, float yaw)
        {
            var c = q.c; HProp(q, "furnace", c - f * 2.6f, yaw, 1, new Vector3(1.4f, 2, 1)); World.Fire(q.root, c - f * 2.15f + Vector3.up * .42f, .22f); World.AddLight(q, c - f * 1.7f + Vector3.up * .8f, new Color(1.5f, .7f, .25f), 7); Prop(q, "anvil", c - f * 1.3f + side * 1.15f, yaw + 30, 1, true, new Vector3(.6f, .6f, .5f)); Npc.Add(q.root, c - f * 1.45f - side * .15f, yaw, 1, 0, "Smithy").Set(1, 0, new[] { 0, new Gear { id = 10, rar = 2 }.Pack, new Gear { id = 11, rar = 2 }.Pack, 0 }); int left = 3; var b = new GameObject("smith").transform; b.SetParent(q.root, false); b.position = c + f * .30f + Vector3.up * .66f; b.rotation = Quaternion.LookRotation(-f) * Quaternion.Euler(8, 0, 0); var h = UI.Text(b, "", .5f, new Color(1, .8f, .45f)); h.transform.localPosition = Vector3.up * .30f; UI.Add(new Thing { t = b, r = .01f, room = q, tick = dt => { string s = left > 0 ? "THE SMITH  <size=75%>" + left + (left == 1 ? " job left" : " jobs left") : "THE FIRE IS OUT"; if (h.text != s) h.text = s; } });
            for (int k = 0; k < 2; k++)
            {
                int i = k; float x = k == 0 ? -.34f : .34f; int Up() => Rewards.Price(38 + 34 * Me.wpn[i].rar + 3 * Mathf.Min(Run.floor, 12)); int Count() { int n = 0; foreach (var a in Wpn.AffAll) if ((Me.wpn[i].aff & a) != 0) n++; return n; } int En() => Rewards.Price(34 + 30 * Count() + 3 * Mathf.Min(Run.floor, 12)); void Spark() { left--; Snd.Play("bonk", c, 1); Snd.Ui("upgrade"); Fx.Burst(Fx.T.Spark, c - f * 1.3f + side * 1.15f + Vector3.up * .7f, 40, 4, .07f, .7f, new Color(1, .7f, .3f), default, 2); } string hand = k == 0 ? "LEFT  " : "RIGHT  ";
                var a0 = new Btn(b, new Vector3(x, .13f, 0), .64f, .17f, "", UI.Gold, () => { int p = Up(); if (Me.bananas < p) return; Me.bananas -= p; var w = Me.wpn[i]; w.rar++; Me.wpn[i] = w; Spark(); UI.Toast(w.Name.ToUpper(), Wpn.RarName[w.rar] + " now!  " + Mathf.RoundToInt(w.Dmg) + " damage", 2.4f, w.Col); }, .27f); a0.can = () => left > 0 && Me.wpn[i].k != WK.Fist && Me.wpn[i].rar < 4 && Me.bananas >= Up(); a0.text = () => hand + Me.wpn[i].Name + "\n<size=85%>" + (Me.wpn[i].rar >= 4 ? "already legendary" : "make it " + Wpn.RarName[Me.wpn[i].rar + 1] + "  " + Up() + " bananas");
                var a1 = new Btn(b, new Vector3(x, -.06f, 0), .64f, .17f, "", UI.Purple, () => { int p = En(); if (Me.bananas < p) return; Me.bananas -= p; var w = Me.wpn[i]; var l = new List<Aff>(); foreach (var q2 in Wpn.AffAll) if ((w.aff & q2) == 0) l.Add(q2); var pick = l[UnityEngine.Random.Range(0, l.Count)]; w.aff |= pick; Me.wpn[i] = w; Spark(); UI.Toast("ENCHANTED!", Wpn.AffText(pick), 3, new Color(.85f, .6f, 1)); }, .27f); a1.can = () => left > 0 && Me.wpn[i].k != WK.Fist && Count() < 3 && Me.bananas >= En(); a1.text = () => "ENCHANT " + hand.Trim() + "\n<size=85%>" + (Count() >= 3 ? "it is full of magic" : "a random power  " + En() + " bananas");
            }
        }

        // ---------- a friend in need
        static readonly string[] thanks = { "Thank you! I thought I'd be stew.", "You came! Here, take this.", "Three weeks. Only turnips. THREE WEEKS." };
        static void Captive(Room q, Vector3 f, float yaw)
        {
            var at = World.Local(q, q.c - f * 9); at = q.c + (at - q.c) * .62f; HProp(q, "cage", at, yaw, 1); var box = U.Box(q.root, at - q.root.position + Vector3.up * .95f, new Vector3(1.05f, 1.9f, 1.05f), K.World, "cage"); q.occ.Add(new Vector4(at.x, at.z, .8f, 2)); for (int i = 0; i < q.nav.Length; i++) if ((q.CellPos(i) - at).Flat().magnitude < 1.05f) q.nav[i] = 1; q.spots.RemoveAll(s => (s - at).Flat().magnitude < 1.4f); var rot = Quaternion.Euler(0, yaw, 0); var hinge = new GameObject("hinge").transform; hinge.SetParent(q.root, false); hinge.position = at + rot * new Vector3(.29f, .07f, .50f); hinge.rotation = rot * Quaternion.Euler(0, 180, 0); U.Go("door", hinge, Res.Mesh("cage_door"), Res.Char("Hall")); var r = new Rng(q.seed + 41); var n = Npc.Add(q.root, at + Vector3.up * .10f, yaw, r.I(Cosmetics.Furs.Length), 0, "Prisoner"); n.say = new[] { "Help! Over here!", "Beat them! I believe in you!" }; float open = 0; bool free = false;
            UI.Add(new Thing { t = hinge, r = .01f, room = q, tick = dt => { if (q.state != RS.Done) return; if (!free) { free = true; Snd.Play("door_open", at, .8f, 1.3f); Snd.Play("cheer", at, 1); n.say = thanks; n.cheer = 6; } if (open < 1) { open = Mathf.Min(1, open + dt * 1.5f); hinge.rotation = rot * Quaternion.Euler(0, 180 - 118 * U.OutBack(open), 0); } } });
        }
        /// <summary>Extra presents after the fights in the new rooms.</summary>
        public static void RewardNew(Room q, Vector3 at)
        {
            var f = Rewards.DoorDir(q); var side = Vector3.Cross(Vector3.up, f); if (q.type == RT.Arena) { Rewards.GearStand(World.Free(q, q.c + side * 1.5f), Rewards.RollGear(2.6f, 2), q); Rewards.Boons(World.Free(q, q.c - side * 1.6f + f * .5f), 1, q, true); Loot.Bananas(at + Vector3.up * .6f, 20 + 4 * Mathf.Min(Run.floor, 12)); Loot.Golden(at + Vector3.up * .6f, 2); } else { Rewards.GearStand(World.Free(q, q.c + f * .5f), Rewards.RollGear(1.4f, 1), q); Loot.Bananas(at + Vector3.up * .6f, 12 + 3 * Mathf.Min(Run.floor, 12)); UI.Toast("YOU SAVED A BABOON!", "They want you to have this", 3, new Color(.7f, 1, .6f)); }
        }
        /// <summary>What a chest holds.</summary>
        static void ChestLoot(Room q, Vector3 p, float luck) { float r = U.Rand; if (q.type == RT.Secret && U.P(.55f)) { Rewards.RelicStand(p, q); return; } if (q.type == RT.Climb && U.P(.30f)) { Rewards.RelicStand(p, q); return; } if (r < .34f) Rewards.GearStand(p, Rewards.RollGear(luck, luck > 1.5f ? 1 : 0), q); else if (r < .66f) Rewards.Stand(p, Rewards.RollWeapon(luck), 0, q); else Rewards.Boons(p, luck > 1 ? 1 : 0, q, true); }
    }

    public static partial class World
    {
        // ---------- picking up pots, crates and barrels
        public static void AddLight(Room q, Vector3 p, Color c, float range) { q.lights.Add(new LightSrc(p, c, range)); if (cur == q) Look.lights.Add(new LightSrc(p, c, range)); }
        /// <summary>Something loose close to a hand, or -1.</summary>
        public static int Loose(Vector3 p, float reach) { if (cur == null) return -1; int b = -1; float bd = reach; for (int i = 0; i < cur.brk.Count; i++) { var k = cur.brk[i]; if (k.gone || k.kind == "crackwall") continue; var c = k.p + Vector3.up * Mathf.Clamp(p.y - k.p.y, .05f, k.h); float d = Mathf.Max(0, (c - p).Flat().magnitude - k.r * 1.15f) + Mathf.Abs(c.y - p.y); if (d < bd) { bd = d; b = i; } } return b; }
        public static string TakeLoose(int i) { var k = cur.brk[i]; Net.ToHost(Net.Begin(Ev.Act).B(cur.id).B(3).B(i)); k.gone = true; k.t.gameObject.SetActive(false); Physics.SyncTransforms(); return k.kind; }
        public static void Taken(Room q, int i) { if (i >= q.brk.Count) return; var k = q.brk[i]; k.gone = true; if (k.t) k.t.gameObject.SetActive(false); }

        // ---------- palace furniture
        static void PalaceWall(Room q, List<LightSrc> L, Rng r, Vector3 w, Vector3 inn, Quaternion rot, float k)
        {
            if (k < .20f) mh.Add("longbanner", w + inn * .10f + Vector3.up * 1.25f, rot, new Vector3(.92f, .98f, 1), 1); else if (k < .38f) { mh.Add("window", w + inn * .03f + Vector3.up * 1.05f, rot, .98f, 1); Glow(L, w + inn * 1.1f + Vector3.up * 2.1f, new Color(.55f, .75f, 1.35f), 4.6f, 0); } else if (k < .54f) { mh.Add("icespikes", w + inn * .55f, Quaternion.Euler(0, r.R(0, 360), 0), r.R(.8f, 1.15f)); Glow(L, w + inn * .7f + Vector3.up * .6f, new Color(.45f, .85f, 1.3f), 3.6f, .16f); } else if (k < .68f) mh.Add("snowpile", w + inn * .45f, rot * Quaternion.Euler(0, r.R(-20, 20), 0), r.R(1, 1.35f)); else if (k < .80f) mh.Add("statue", w + inn * .52f, rot, .92f); else if (k < .90f) mh.Add("crossed", w + inn * .05f + Vector3.up * 2.2f, rot, .9f, 1);
            if (r.P(.45f)) mh.Add("icicles", w + inn * .30f + Vector3.up * 4.32f, rot * Quaternion.Euler(0, r.R(-12, 12), 0), r.R(.75f, 1.25f), 1);
        }
        /// <summary>A tower of two blocks with ivy, so you can climb up on every side.</summary>
        static void TowerBlock(Room q, Vector3 p) { Block(p); Block(p + Vector3.up * 1.2f); U.Box(q.root, p - q.c + Vector3.up * 1.18f, new Vector3(1.88f, 2.36f, 1.88f), K.World, "tower"); for (int d = 0; d < 4; d++) { var o = new Vector3(dx[d], 0, dz[d]); Ivy(q.root, p + o * .985f + Vector3.up * .02f, U.YawOf(o), .92f, .77f); } }
        /// <summary>A small mirror picture for every room makes wet stone, ice and marble shine.</summary>
        static Material RoomFloor(Room q)
        {
            float wet = bm == Biome.All[0] ? .75f : bm == Biome.All[1] ? .0f : bm == Biome.All[2] ? .55f : .30f, amt = bm == Biome.All[0] ? .62f : bm == Biome.All[1] ? .30f : bm == Biome.All[2] ? .72f : .85f; var c = q.c + Vector3.up * .9f; var h = new Vector3(q.HW, 2.2f, q.HH); var m = new Material(floorM); return Shiny(m, c, h, Mirror(c, h, q.lights, 24), amt, wet);
        }
    }
}
