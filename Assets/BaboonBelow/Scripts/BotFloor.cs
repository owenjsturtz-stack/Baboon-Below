using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Robot tests for floors and rooms. Only test builds use this.</summary>
    public static partial class Bot
    {
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepFloor(string a, string[] w, ref Func<bool> ok, ref float max)
        {
            if (a == "gaps") { Gaps(); return true; }
            if (a != "tile") return false; LookAt(w[1][0]); return true;
        }
        /// <summary>Goes to the first tile of a kind and looks at it.</summary>
        static bool LookAt(char c)
        {
            foreach (var q in World.rooms) if (q.map != null) for (int x = 0; x < q.w; x++) for (int z = 0; z < q.h; z++) if (q.map[x, z] == c) { var p = q.TilePos(x, z); var d = (q.c - p).Flat(); d = d.magnitude < .5f ? Vector3.forward : d.normalized; var at = World.Free(q, p + d * 3.6f); Rig.I.Teleport(at, U.YawOf(p - at)); galAt = p + Vector3.up * (c == 'H' ? 1.8f : .4f); return true; }
            return false;
        }
        /// <summary>How far a hand stops from the picture of walls and things. Above zero it sinks in, below zero it stops in the air.</summary>
        static void Gaps()
        {
            if (World.feel.Count == 0) return; foreach (var q in World.rooms) for (var t = q.root; t; t = t.parent) t.gameObject.SetActive(true); foreach (var l in World.links) for (var t = l.root; t; t = t.parent) t.gameObject.SetActive(true); Physics.SyncTransforms(); Tests.Say("SKIN triangles " + World.skinIn + " kept " + World.skinOut + " time " + World.skinMs.ToString("0") + " ms");
            foreach (bool thing in new[] { false, true })
            {
                var who = new Dictionary<string, int>(); var soft = new Dictionary<string, int>(); int ghost = 0; int n = 0, sink = 0, air = 0; float sum = 0, worstIn = 0, worstAir = 0; foreach (var q in World.feel) if (q.thing == thing && q.p.y < 3.6f)
                {
                    var from = q.p + q.n * .30f; if (Physics.CheckSphere(from, Rig.HandR, K.HandMask) || Physics.Linecast(from, q.p + q.n * .02f, 0)) continue; float want = .30f - Rig.HandR, got = Physics.SphereCast(from, Rig.HandR, -q.n, out var h, .30f + .25f, K.HandMask) ? h.distance : .55f; float g = got - want; n++; sum += Mathf.Abs(g); if (g > .03f) { sink++; string k = q.name + " y" + q.p.y.ToString("0") + (q.name == "stone" ? " x" + q.p.x.ToString("0") + " z" + q.p.z.ToString("0") : ""); soft[k] = soft.TryGetValue(k, out int c) ? c + 1 : 1; } if (g < -.03f) { air++; if (!(h.collider is MeshCollider)) { ghost++; var k = h.collider.name + (h.collider.transform.parent ? "/" + h.collider.transform.parent.name.Split(' ')[0] : ""); who[k] = who.TryGetValue(k, out int c) ? c + 1 : 1; } } worstIn = Mathf.Max(worstIn, g); worstAir = Mathf.Min(worstAir, g);
                }
                if (n > 0) Tests.Say("FEEL " + (thing ? "things" : "walls") + " " + n + " spots, on average " + (sum / n * 100).ToString("0.0") + " cm off, hand sinks in at " + (sink * 100f / n).ToString("0") + " %, stops in the air at " + (air * 100f / n).ToString("0") + " %, worst " + (worstIn * 100).ToString("0") + " and " + (worstAir * 100).ToString("0") + " cm, by something invisible " + (ghost * 100f / n).ToString("0.0") + " %: " + string.Join(", ", System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(who, x => x.Value), 9)) + " | sinks: " + string.Join(", ", System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(soft, x => x.Value), 14)));
            }
        }
        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestFloor()
        {
            if (Tests.extra.TryGetValue("-bb-plans", out var n)) return PlanTest(int.Parse(n)); if (Tests.extra.TryGetValue("-bb-floorpic", out var s)) return FloorPic(int.Parse(s)); if (Tests.extra.TryGetValue("-bb-meshes", out var l)) return Sizes(l); return null;
        }
        static IEnumerator Sizes(string l) { yield return null; foreach (var n in l.Split(',')) if (Res.Has(n)) { var m = Res.Mesh(n); Tests.Say("MESH " + n + " from " + m.bounds.min.ToString("0.00") + " to " + m.bounds.max.ToString("0.00") + " triangles " + m.triangles.Length / 3); } else Tests.Say("MESH " + n + " is missing"); Tests.Quit(); }
        static void SetFloor(int seed, int k) { Run.seed = seed; Run.first = k % 3; Run.curse = k % 4 == 3 ? k / 4 % 11 : 0; }
        /// <summary>One number for everything the plan of a floor says.</summary>
        static uint HashFloor()
        {
            uint h = 2166136261; void A(int v) { h = (h ^ (uint)v) * 16777619; } foreach (var q in World.rooms) { A(q.id); A((int)q.type); A((int)q.reward); A(q.cell.x); A(q.cell.y); A(Mathf.RoundToInt(q.c.x * 100)); A(Mathf.RoundToInt(q.c.z * 100)); A(q.w); A(q.h); A(q.depth); A(q.seed); A(q.theme); A(Mathf.RoundToInt(q.top * 100)); A(Mathf.RoundToInt(q.vault * 100)); foreach (int l in q.link) A(l); foreach (char c in q.map) A(c); foreach (var n in q.nav) A(n); }
            foreach (var l in World.links) { A(l.a.id); A(l.b.id); A(l.dir); A(l.secret ? 1 : 0); A(l.sealedDoor ? 1 : 0); foreach (var p in l.parts) { A(Mathf.RoundToInt(p.a * 100)); A(Mathf.RoundToInt(p.b * 100)); A(Mathf.RoundToInt(p.l * 100)); A(Mathf.RoundToInt(p.r * 100)); A(p.pit ? 1 : 0); } } return h;
        }
        /// <summary>The ground a room or a corridor covers: middle and half size.</summary>
        static Vector4 Ground(Room q) => new Vector4(q.c.x, q.c.z, q.HW, q.HH);
        static Vector4 Ground(Link l) { bool x = l.dir % 2 == 1; float s0 = x ? l.a.c.x + l.a.HW : l.a.c.z + l.a.HH, s1 = x ? l.b.c.x - l.b.HW : l.b.c.z - l.b.HH, w = 1.5f; foreach (var p in l.parts) w = Mathf.Max(w, Mathf.Max(p.l, p.r)); return x ? new Vector4((s0 + s1) * .5f, l.a.c.z, (s1 - s0) * .5f, w) : new Vector4(l.a.c.x, (s0 + s1) * .5f, w, (s1 - s0) * .5f); }
        static bool Clash(Vector4 a, Vector4 b, float more) => Mathf.Abs(a.x - b.x) < a.z + b.z + more && Mathf.Abs(a.y - b.y) < a.w + b.w + more;
        /// <summary>Everything that must be right on a floor. Empty when it is.</summary>
        static string CheckFloor(int f)
        {
            string e = ""; var R = World.rooms; int fi = f % 6, fights = 0, ends = 0, secret = 0, shops = 0; foreach (var q in R)
            {
                int need = 0; for (int d = 0; d < 4; d++) if (q.link[d] >= 0) need |= 1 << d; if (!World.Fits(q.map, need)) e += " room " + q.id + " " + q.type + " has a blocked door or an island;"; if (q.type is RT.Combat or RT.Elite) fights++; if (q.type is RT.Boss or RT.Exit) { ends++; if (q.links.Count != 1) e += " the end has " + q.links.Count + " doors;"; if (q.type == RT.Boss != (fi % 2 == 1)) e += " wrong end;"; bool hole = false; foreach (char c in q.map) hole |= c == 'X'; if (!hole) e += " no way down;"; } if (q.type == RT.Secret) secret++; if (q.type == RT.Shop) shops++;
                bool roomy = !q.Fight && q.type is not (RT.Climb or RT.Challenge or RT.Exit); if (roomy) for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (q.map[q.w / 2 + x, q.h / 2 + z] != '.') e += " " + q.type + " has no free middle;"; if (q.type is RT.Levers or RT.Smith && (q.w < 7 || q.h < 7)) e += " " + q.type + " too small;"; if (q.type == RT.Climb && Array.IndexOf(World.Letters(q), 'C') < 0) e += " no tower;"; if (q.nav == null || q.nav.Length != q.w * q.h * 4) e += " grid;"; if (q.top < 3.5f) e += " too low;";
            }
            if (fights != 4 + (fi >= 2 ? 1 : 0)) e += " " + fights + " fights;"; if (ends != 1) e += " " + ends + " ends;"; if (secret < 1 || secret > 2) e += " " + secret + " secret rooms;"; if (shops != 1) e += " " + shops + " shops;";
            var got = new HashSet<int> { 0 }; var todo = new List<Room> { R[0] }; for (int i = 0; i < todo.Count; i++) foreach (var l in todo[i].links) if (!l.secret && got.Add(l.Other(todo[i]).id)) todo.Add(l.Other(todo[i])); if (got.Count != R.Count - secret) e += " only " + got.Count + " of " + (R.Count - secret) + " rooms can be reached;";
            for (int i = 0; i < R.Count; i++) { for (int j = 0; j < i; j++) if (Clash(Ground(R[i]), Ground(R[j]), 2)) e += " rooms " + i + " and " + j + " touch;"; foreach (var l in World.links) if (l.a != R[i] && l.b != R[i] && Clash(Ground(R[i]), Ground(l), 1.2f)) e += " a corridor runs into room " + i + ";"; }
            for (int i = 0; i < World.links.Count; i++) for (int j = 0; j < i; j++) if (Clash(Ground(World.links[i]), Ground(World.links[j]), .8f)) e += " two corridors cross;"; foreach (var l in World.links) { var v = l.b.c - l.a.c; if (Mathf.Abs(l.dir % 2 == 1 ? v.z : v.x) > .01f) e += " a corridor is not straight;"; var g = Ground(l); if ((l.dir % 2 == 1 ? g.z : g.w) * 2 < 2.9f) e += " a corridor is too short;"; }
            return e;
        }
        /// <summary>Plans thousands of floors and checks every one of them, without building anything.</summary>
        static IEnumerator PlanTest(int n)
        {
            yield return new WaitForSeconds(.5f); int floors = 0, bad = 0, twice = 0, same = 0, rooms = 0, links = 0; var style = new int[World.StyleName.Length]; var len = new int[8]; float longest = 0, shortest = 99, wide = 0; double ms = 0, worst = 0; var kinds = new int[5]; var sw = new System.Diagnostics.Stopwatch(); World.plainRooms = World.madeRooms = 0; string far = ""; for (int k = 0; k < n; k++)
            {
                int seed = k * 7919 + 1, last = -1; SetFloor(seed, k); for (int f = 0; f < 12; f++)
                {
                    sw.Restart(); World.Plan(seed, f); double t = sw.Elapsed.TotalMilliseconds; ms += t; worst = Math.Max(worst, floors > 5 ? t : 0); floors++; uint h = HashFloor(); string e = CheckFloor(f); int p0 = World.plainRooms, m0 = World.madeRooms; World.Plan(seed, f); World.plainRooms = p0; World.madeRooms = m0; if (HashFloor() != h) twice++; if (e != "") { bad++; if (bad < 12) Tests.Say("BAD FLOOR seed " + seed + " floor " + f + " " + World.StyleName[World.style] + ":" + e); }
                    style[World.style]++; if (World.style == last) same++; last = World.style; rooms += World.rooms.Count; float x0 = 0, x1 = 0, z0 = 0, z1 = 0; foreach (var q in World.rooms) { var g = Ground(q); x0 = Mathf.Min(x0, g.x - g.z); x1 = Mathf.Max(x1, g.x + g.z); z0 = Mathf.Min(z0, g.y - g.w); z1 = Mathf.Max(z1, g.y + g.w); } wide = Mathf.Max(wide, Mathf.Max(x1 - x0, z1 - z0));
                    foreach (var l in World.links) { links++; var g = Ground(l); float s = (l.dir % 2 == 1 ? g.z : g.w) * 2; if (s > longest) { longest = s; far = "seed " + seed + " floor " + f + " " + World.StyleName[World.style]; } shortest = Mathf.Min(shortest, s); len[Mathf.Clamp((int)(s / 3), 0, 7)]++; kinds[l.kind]++; }
                }
                if (k % 25 == 0) yield return null;
            }
            string st = ""; for (int i = 0; i < style.Length; i++) st += " " + World.StyleName[i] + " " + style[i]; int never = 0; string which = ""; for (int i = 0; i < World.shownAt.Length; i++) if (World.shownAt[i] == 0) { never++; which += " " + i; }
            Tests.Say("PLANS " + floors + " floors, bad " + bad + ", different the second time " + twice + ", same kind twice in a row " + same + ", rooms " + (rooms / (float)floors).ToString("0.0") + " a floor, " + World.madeRooms + " made up, stayed empty " + World.plainRooms + ", widest floor " + wide.ToString("0") + " m, time " + (ms / floors).ToString("0.00") + " ms, worst " + worst.ToString("0.0")); Tests.Say("KINDS" + st); Tests.Say("CORRIDORS " + links + ", " + shortest.ToString("0.0") + " to " + longest.ToString("0.0") + " m (" + far + "), by length 0-3-6-9-12-15-18-21: " + string.Join(" ", len) + ", straight " + kinds[0] + " niche " + kinds[1] + " wide " + kinds[2] + " bridge " + kinds[3] + " long " + kinds[4]); Tests.Say("DRAWINGS " + World.shownAt.Length + ", never used " + never + which); Tests.Quit();
        }
        /// <summary>Paints the maps of the first six floors of some runs into one picture.</summary>
        static IEnumerator FloorPic(int first)
        {
            yield return new WaitForSeconds(.5f); const int S = 290, cols = 6, rowsN = 3; var px = new Color32[S * cols * S * rowsN]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(14, 12, 18, 255); var pal = new Dictionary<char, Color> { ['#'] = new Color(.2f, .2f, .25f), ['B'] = new Color(.75f, .45f, .2f), ['b'] = new Color(.8f, .6f, .4f), ['C'] = new Color(1, .3f, .1f), ['L'] = new Color(1, .9f, .3f), ['~'] = new Color(.1f, .15f, .5f), ['Y'] = new Color(.1f, .4f, .4f), ['='] = new Color(1, .6f, .1f), ['H'] = new Color(1, .2f, 1), ['^'] = Color.red, ['v'] = new Color(1, .4f, .4f), ['A'] = new Color(.8f, 0, 0), ['o'] = new Color(.6f, .3f, 1), ['i'] = Color.green, ['y'] = new Color(.3f, .7f, .3f), ['X'] = Color.white };
            for (int k = 0; k < cols * rowsN; k++)
            {
                int seed = first + k / cols, f = k % cols; SetFloor(seed, k / cols); World.Plan(seed, f); Vector2 lo = Vector2.one * 999, hi = -lo; foreach (var q in World.rooms) { lo = Vector2.Min(lo, new Vector2(q.c.x - q.HW, q.c.z - q.HH)); hi = Vector2.Max(hi, new Vector2(q.c.x + q.HW, q.c.z + q.HH)); } float sc = Mathf.Min(2, (S - 12) / Mathf.Max(hi.x - lo.x, hi.y - lo.y)); var mid = (lo + hi) * .5f; int ox = k % cols * S, oy = (rowsN - 1 - k / cols) * S; Tests.Say("PIC seed " + seed + " floor " + f + " " + World.StyleName[World.style] + " sizes " + World.sizes + " rooms " + World.rooms.Count + " size " + (hi - lo).ToString("0"));
                for (int x = 1; x < S; x++) for (int y = 1; y < S; y++)
                {
                    var p = new Vector3(mid.x + (x - S * .5f) / sc, .5f, mid.y + (y - S * .5f) / sc); Color c = Color.clear; foreach (var q in World.rooms) if (q.In(p, 0)) { char t = q.Tile(p); if (t == 'W') continue; c = pal.TryGetValue(t, out var pc) ? pc : q.type == RT.Combat ? new Color(.62f, .58f, .52f) : q.type == RT.Start ? new Color(.3f, .9f, .4f) : World.TypeCol(q.type) * .85f; } if (c.a == 0) foreach (var l in World.links) foreach (var t in l.parts) if (l.InPart(p, t, 0)) c = t.pit ? Mathf.Abs(l.Across(p)) < .95f ? pal['='] : pal['~'] : l.secret ? new Color(.35f, .35f, .45f) : new Color(.45f, .42f, .38f); if (c.a > 0) { c.a = 1; px[(oy + y) * S * cols + ox + x] = c; }
                }
                yield return null;
            }
            var tex = new Texture2D(S * cols, S * rowsN, TextureFormat.RGB24, false); tex.SetPixels32(px); System.IO.File.WriteAllBytes(System.IO.Path.Combine(Tests.shots, "floors.png"), tex.EncodeToPNG()); Tests.Say("PIC done"); Tests.Quit();
        }
    }
}
