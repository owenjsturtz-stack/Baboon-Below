using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    public static partial class World
    {
        // ---------- the golden door in the front wall of the castle and the room behind it
        public const float DoorX = 8.5f, DoorW = .95f, DoorH = 2.6f, Rx0 = 5.5f, Rx1 = 11.5f, Rz0 = 14.4f, Rz1 = 21.4f, Rh = 4.3f; public static Transform OwnerRoot { get; private set; }
        /// <summary>The front wall of an aisle, with an opening for the door at dx.</summary>
        static void DoorWall(Vector3 mid, float X1, float X2, float DoorX)
        {
            float a = DoorX - DoorW, b = DoorX + DoorW; Rect(mw, new Vector3(X1, 0, Z1), Vector3.right * (a - X1), Vector3.up * 7.9f, mid, 2.6f, AoW, .9f, .35f); Rect(mw, new Vector3(b, 0, Z1), Vector3.right * (X2 - b), Vector3.up * 7.9f, mid, 2.6f, AoW, .9f, .35f); Rect(mw, new Vector3(a, DoorH, Z1), Vector3.right * (b - a), Vector3.up * (7.9f - DoorH), mid, 2.6f, AoW, .9f, .35f);
            foreach (var (x0, x1) in new[] { (X1, a - .32f), (b + .32f, X2) }) Bar(mw, new Vector3((x0 + x1) * .5f, .24f, Z1 - .07f), new Vector3((x1 - x0) * .5f, .24f, .07f), 1.3f, AoF);
            foreach (float x in new[] { a, b }) Rect(mw, new Vector3(x, 0, Z1), Vector3.forward * (Rz0 - Z1), Vector3.up * DoorH, new Vector3(DoorX, 1, Z1 + .2f), 1.3f, AoA); Rect(mw, new Vector3(a, DoorH, Z1), Vector3.right * (b - a), Vector3.forward * (Rz0 - Z1), new Vector3(DoorX, 0, Z1 + .2f), 1.3f, AoA);
        }
        static void DoorSolids(Action<Vector3, Vector3, float, string> solid)
        {
            float a = DoorX - DoorW, b = DoorX + DoorW, t = Rz0 - Z1, z = (Rz0 + Z1) * .5f; ModSolids(solid); solid(new Vector3((ModX1 + X1) * .5f, 7, Z1 + .5f), new Vector3(X1 - ModX1, 16, 1), 0, "wall"); solid(new Vector3((X1 + a) * .5f, 7, z), new Vector3(a - X1, 16, t), 0, "wall"); solid(new Vector3((b + 13) * .5f, 7, z), new Vector3(13 - b, 16, t), 0, "wall"); solid(new Vector3(DoorX, (DoorH + 15) * .5f, z), new Vector3(b - a + .1f, 15 - DoorH, t), 0, "wall");
        }
        static float AoO(Vector3 p) { float d = Mathf.Min(Mathf.Min(p.x - Rx0, Rx1 - p.x), Mathf.Min(p.z - Rz0, Rz1 - p.z)); return p.y < .5f && d > .05f ? Mathf.Lerp(.55f, 1, Mathf.Clamp01(d / 1.3f)) : Mathf.Lerp(.60f, 1, Mathf.Clamp01(p.y / 1.2f)) * Mathf.Lerp(1, .78f, Mathf.Clamp01((p.y - 3.1f) / 1.2f)); }
        /// <summary>Red carpet, throne, gold and candle light. Has its own lamps, so nothing of it shines through the wall.</summary>
        static void OwnerHall(Transform t, List<LightSrc> all)
        {
            var o = OwnerRoot = new GameObject("Owner room").transform; o.SetParent(t, false); var L = new List<LightSrc>(); float mx = (Rx0 + Rx1) * .5f, mz = (Rz0 + Rz1) * .5f, w = Rx1 - Rx0, l = Rz1 - Rz0; var mid = new Vector3(mx, 1.8f, mz); var back = Quaternion.Euler(0, 180, 0); var stone = Tile("hall_wall", Color.white); stone.SetColor(P.Tint, new Color(.78f, .55f, .72f));
            void Solid(Vector3 c, Vector3 s, float yaw = 0) { var b = U.Box(o, c, s, K.World, "owner"); if (yaw != 0) b.transform.localRotation = Quaternion.Euler(0, yaw, 0); }
            // light: a chandelier, two fires and candles
            var ch = new Vector3(mx, 3.35f, mz - .3f); mh.Add("chandelier", ch, Quaternion.Euler(0, 20, 0), .85f, 1); L.Add(new LightSrc(ch + Vector3.down * .3f, bm.torch * 1.25f, 9)); for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; flames.Add((ch + Quaternion.Euler(0, 20, 0) * (U.OnCircle(a, .92f) + Vector3.up * .30f) * .85f, .08f, 1, bm.torch * .8f)); }
            foreach (int s in new[] { -1, 1 }) { var p = new Vector3(mx + s * 2.55f, 0, Rz0 + .55f); mp.Add("brazier", p, Quaternion.Euler(0, s * 40, 0), .95f); flames.Add((p + Vector3.up * .82f, .22f, 0, bm.torch)); L.Add(new LightSrc(p + new Vector3(-s * .3f, 1.15f, .3f), bm.torch, 5.5f)); Solid(p + Vector3.up * .4f, new Vector3(.45f, .8f, .45f)); }
            L.Add(new LightSrc(new Vector3(mx, 2.6f, Rz1 - 2.4f), new Color(1.5f, 1.05f, .50f), 5.5f)); L.Add(new LightSrc(new Vector3(mx - 2, 1.7f, 17.0f), new Color(1.1f, .35f, .30f), 3.2f)); L.Add(new LightSrc(new Vector3(mx + 2, 1.9f, 17.6f), new Color(.45f, .55f, 1.15f), 3.4f));
            // walls, floor, ceiling
            var ow = new MeshB(); Rect(ow, new Vector3(Rx0, 0, Rz0), Vector3.forward * l, Vector3.up * Rh, mid, 2.6f, AoO); Rect(ow, new Vector3(Rx1, 0, Rz0), Vector3.forward * l, Vector3.up * Rh, mid, 2.6f, AoO); Rect(ow, new Vector3(Rx0, 0, Rz1), Vector3.right * w, Vector3.up * Rh, mid, 2.6f, AoO); float a0 = DoorX - DoorW, b0 = DoorX + DoorW; Rect(ow, new Vector3(Rx0, 0, Rz0), Vector3.right * (a0 - Rx0), Vector3.up * Rh, mid, 2.6f, AoO); Rect(ow, new Vector3(b0, 0, Rz0), Vector3.right * (Rx1 - b0), Vector3.up * Rh, mid, 2.6f, AoO); Rect(ow, new Vector3(a0, DoorH, Rz0), Vector3.right * (b0 - a0), Vector3.up * (Rh - DoorH), mid, 2.6f, AoO); Put(o, "owner stone", ow, stone, L, noOcc, Vector3.zero);
            var fl = new MeshB(); Rect(fl, new Vector3(Rx0, 0, Z1), Vector3.right * w, Vector3.forward * (Rz1 - Z1), mid, 2.8f, AoO, .62f); for (int i = 0; i < fl.t.Count; i++) fl.t[i] = new Vector4(1, 0, 0, -1); Put(o, "owner floor", fl, Tile("hall_floor", Color.white), L, noOcc, Vector3.zero);
            var cl = new MeshB(); Rect(cl, new Vector3(Rx0, Rh, Rz0), Vector3.right * w, Vector3.forward * l, mid, 2.4f, p => .9f); Put(o, "owner ceiling", cl, vaultM, L, noOcc, Vector3.zero); foreach (float z in new[] { Rz0 + .12f, mz, Rz1 - .12f }) Bar(mk, new Vector3(mx, Rh - .10f, z), new Vector3(w * .5f, .10f, .12f), 1.6f, v => .95f); foreach (float x in new[] { Rx0 + .10f, Rx1 - .10f }) Bar(mk, new Vector3(x, Rh - .10f, mz), new Vector3(.10f, .10f, l * .5f), 1.6f, v => .95f);
            foreach (float x in new[] { Rx0 + .05f, Rx1 - .05f }) Bar(mk, new Vector3(x, .14f, mz), new Vector3(.05f, .14f, l * .5f), 1.6f, AoO); Bar(mk, new Vector3(mx, .14f, Rz1 - .05f), new Vector3(w * .5f, .14f, .05f), 1.6f, AoO);
            var oc = new MeshB(); // a red carpet that runs up to the throne
            void Rug(float x0, float z0, float x1, float z1, float y) { int s = oc.v.Count; Rect(oc, new Vector3(x0, y, z0), Vector3.right * (x1 - x0), Vector3.forward * (z1 - z0), Vector3.up * 50, 2.6f, AoO, .65f); for (int i = s; i < oc.t.Count; i++) oc.t[i] = new Vector4(1, 0, 0, -1); foreach (float x in new[] { x0, x1 }) Bar(mk, new Vector3(x, y - .004f, (z0 + z1) * .5f), new Vector3(.03f, .012f, (z1 - z0) * .5f), 1.6f, v => 1.25f, false); }
            float sz = Rz1 - 2.05f; Rug(mx - .85f, Z1 + .02f, mx + .85f, sz, .014f); Bar(mw, new Vector3(mx, .13f, (sz + Rz1) * .5f), new Vector3(1.75f, .13f, (Rz1 - sz) * .5f), 1.3f, AoO); Rug(mx - .85f, sz + .02f, mx + .85f, Rz1 - .5f, .274f); Put(o, "owner carpet", oc, carpetM, L, noOcc, Vector3.zero); Solid(new Vector3(mx, .13f, (sz + Rz1) * .5f), new Vector3(3.5f, .26f, Rz1 - sz));
            var th = new Vector3(mx, .26f, Rz1 - .72f); mh.Add("throne", th, back, 1.05f); Solid(th + new Vector3(0, 1.3f, .12f), new Vector3(1.25f, 2.7f, .95f)); mh.Add("crest", new Vector3(mx, 3.62f, Rz1 - .05f), back, .62f, 1);
            foreach (int s in new[] { -1, 1 })
            {
                mh.Add("window", new Vector3(mx + s * 2.15f, 1.25f, Rz1 - .02f), back, .66f, 1); mp.Add("goldpile", new Vector3(mx + s * 2.35f, 0, Rz1 - .75f), Quaternion.Euler(0, s * 60, 0), 1.45f); mp.Add("goldpile", new Vector3(mx + s * 1.45f, .25f, Rz1 - .45f), Quaternion.Euler(0, s * 110, 0), .75f); Solid(new Vector3(mx + s * 2.4f, .22f, Rz1 - .7f), new Vector3(1.0f, .44f, 1.0f)); mi.Add("i_golden", new Vector3(mx + s * 2.3f, .72f, Rz1 - .85f), Quaternion.Euler(30, s * 50, 20), 1.5f, 1); mi.Add("i_golden", new Vector3(mx + s * 2.62f, .52f, Rz1 - 1.05f), Quaternion.Euler(60, s * 10, 0), 1.3f, 1);
                foreach (float z in new[] { Rz0 + 1.75f, Rz1 - 1.9f }) mh.Add("longbanner", new Vector3(s < 0 ? Rx0 + .07f : Rx1 - .07f, 2.0f, z), Quaternion.Euler(0, s * -90, 0), new Vector3(.8f, .92f, 1), 1); mh.Add("candles", new Vector3(mx + s * 1.5f, .26f, sz + .25f), Quaternion.Euler(0, s * 50, 0), 1.0f, 1); foreach (var c in new[] { new Vector3(0, .34f, 0), new Vector3(.10f, .23f, .04f), new Vector3(-.09f, .27f, .05f) }) flames.Add((new Vector3(mx + s * 1.5f, .26f, sz + .25f) + Quaternion.Euler(0, s * 50, 0) * c, .035f, 0, bm.torch));
            }
            mg.Add("r_cup", new Vector3(mx - 2.0f, .64f, Rz1 - 1.05f), Quaternion.Euler(20, 0, 25), 1.2f, 1); mg.Add("r_orb", new Vector3(mx + 2.05f, .56f, Rz1 - 1.15f), Quaternion.identity, 1.2f, 1); mp.Add("pedestal", new Vector3(Rx0 + .95f, 0, 16.3f), Quaternion.Euler(0, 90, 0), .92f); Solid(new Vector3(Rx0 + .95f, .42f, 16.3f), new Vector3(.62f, .84f, .62f)); mh.Add("dais", new Vector3(Rx0 + 1.25f, -.10f, 18.55f), Quaternion.identity, .52f); Solid(new Vector3(Rx0 + 1.25f, .10f, 18.55f), new Vector3(1.05f, .20f, 1.05f), 45);
            Region(o, "owner", L); Flames(o, Vector3.zero); foreach (var (c, s) in new[] { (new Vector3(Rx0 - .5f, 2.4f, 18), new Vector3(1, 5.4f, 8)), (new Vector3(Rx1 + .5f, 2.4f, 18), new Vector3(1, 5.4f, 8)), (new Vector3(mx, 2.4f, Rz1 + .5f), new Vector3(8, 5.4f, 1)), (new Vector3(mx, Rh + .5f, 18), new Vector3(8, 1, 8)) }) Solid(c, s); U.Box(t, new Vector3(mx, -.5f, 18.5f), new Vector3(8, 1, 8), K.World, "floor"); all.AddRange(L);
        }
    }

    /// <summary>
    /// The owner's own room in the castle. The golden door opens by itself for the owner, and for everybody else only
    /// while the owner is there or has opened it for guests.
    /// </summary>
    public static class OwnerRoom
    {
        public static bool guests; static Transform root, door, pad; static float lift; static bool open, was; static float outT; static TextMeshPro sign; static Rude rude; static Transform show;
        static readonly Color gold = new Color(1, .82f, .3f); static Vector3 Door => new Vector3(World.DoorX, 0, World.Z1 + .2f);
        /// <summary>Inside the room or in its doorway.</summary>
        public static bool In(Vector3 p) => p.y > -1.5f && p.y < World.Rh + .3f && (p.x > World.Rx0 - .1f && p.x < World.Rx1 + .1f && p.z > World.Rz0 - .1f && p.z < World.Rz1 + .1f || Mathf.Abs(p.x - World.DoorX) < 1.05f && p.z > World.Z1 - .5f && p.z < World.Rz0 + .2f);
        static bool Deep(Vector3 p) => In(p) && p.z > World.Rz0 + .15f;
        public static void Guests(bool on) { if (guests == on) return; guests = on; if (Run.phase == Phase.Camp) UI.Toast(on ? "THE OWNER ROOM IS OPEN" : "THE OWNER ROOM IS CLOSED", on ? "Look for the golden door in the castle" : "", 3.5f, gold); Owner.changes++; }
        public static void Reset() { guests = false; }
        static Veil veil; public static void Gone() { veil = null; root = door = pad = show = null; sign = null; rude = null; lift = 0; open = was = false; }

        // ---------- furniture that does something
        public static void Furnish(Transform t)
        {
            Gone(); root = t; StaffUi.Board(t); var back = Quaternion.Euler(0, 180, 0); var gm = World.Tile("Owner", new Color(1.5f, 1.3f, 1.1f)); World.Show(t, "owner frame", gm, new List<(string, Vector3, Quaternion, Vector3)> { ("owner_frame", new Vector3(World.DoorX, 0, World.Z1 - .02f), back, Vector3.one), ("owner_pad", new Vector3(World.DoorX + 1.62f, 1.12f, World.Z1 - .035f), back, Vector3.one) });
            door = new GameObject("golden door").transform; door.SetParent(t, false); door.localPosition = Door; door.localRotation = back; for (int i = 0; i < 2; i++) { var side = U.Go("side", door, Res.Mesh("owner_door"), Res.Char("Owner")).transform; side.localPosition = new Vector3(0, 0, i == 0 ? .025f : -.025f); if (i == 1) side.localRotation = back; } U.Box(door, new Vector3(0, 1.3f, 0), new Vector3(1.94f, 2.6f, .16f), K.World, "door"); sign = UI.Text(t, "OWNER ONLY", 2.1f, gold); sign.transform.localPosition = new Vector3(World.DoorX, 4.02f, World.Z1 - .08f);
            pad = new GameObject("keypad").transform; pad.SetParent(t, false); pad.localPosition = new Vector3(World.DoorX + 1.62f, 1.12f, World.Z1 - .09f); var l = UI.Text(pad, "CODE", .52f, new Color(.06f, .20f, .26f)); l.transform.localPosition = new Vector3(0, .15f, .012f); UI.Add(new Thing { t = pad, r = .24f, col = gold, title = () => "Golden Keypad", info = () => Owner.Is ? "You are the owner. The door knows you" : "Type the secret owner code.\nOnly the owner of the game has it", can = () => !Owner.Is, use = h => Keypad() });
            veil = new Veil(t, Door, Vector3.back, gold, () => "the owner"); UI.Add(new Thing { t = door, off = new Vector3(0, 1.2f, .1f), r = .01f, col = gold, title = () => "The Golden Door", info = () => "Only the owner of the game can open it", can = () => !Owner.Is && !open });
            var r = World.OwnerRoot; if (!r) return; var hq = new Vector3(World.Rx0 + .95f, .70f, 16.3f); var hold = Quaternion.LookRotation(Vector3.up, Vector3.right); show = U.Go("hammer on show", r, Res.Mesh("w_ban"), Res.Char("Owner")).transform; show.position = hq; UI.Add(new Thing { t = show, off = new Vector3(0, 0, .45f), r = .40f, col = new Color(1, .6f, .25f), title = () => "The Ban Hammer", info = () => Owner.Is ? "Take it. Hit a player with it to ban them" : "Only the owner can hold it", can = () => !Owner.Hammer, use = h => { if (Owner.Is) Owner.Hammer = true; else { Snd.Ui("deny"); UI.Toast("TOO HEAVY!", "Only the owner can lift it", 2, gold); } }, tick = dt => { bool on = !Owner.Hammer; if (show.localScale.x < .5f == on) show.localScale = on ? Vector3.one : Vector3.one * .001f; show.SetPositionAndRotation(hq, hold); if (on && U.P(dt * 5)) Fx.Emit(Fx.T.Star, hq + new Vector3(U.R(-.2f, .2f), U.R(.3f, .8f), U.R(-.35f, .35f)), Vector3.up * .3f, .13f, .7f, new Color(1, .7f, .3f)); } });
            var h2 = UI.Text(r, "THE BAN HAMMER", .85f, new Color(1, .7f, .35f)); h2.transform.localPosition = new Vector3(World.Rx0 + .95f, 1.72f, 16.3f); h2.transform.localRotation = Quaternion.Euler(0, 275, 0); Board(r); rude = new Rude(r, new Vector3(World.Rx0 + 1.25f, .20f, 18.55f)); var top = UI.Text(r, "", 1.55f, gold, 3.3f); top.transform.localPosition = new Vector3(World.DoorX, .135f, World.Rz1 - 2.05f - .015f); UI.Add(new Thing { t = top.transform, r = .01f, tick = dt => { string s = Name(); if (top.text != s) top.text = s; } }); r.gameObject.SetActive(false);
        }
        static string Name() { string n = Owner.Is ? Save.D.name : null; if (n == null) foreach (var p in Player.All) if (p.owner) n = p.name; return n == null ? "THE OWNER" : n.ToUpper() + "  <size=75%><color=#FFF0CC>made Baboon Below</color></size>"; }
        static void Board(Transform r)
        {
            var b = UI.Board(r, new Vector3(World.Rx1 - .28f, 1.12f, 17.5f), 270, 1.36f, .92f, "MY CASTLE, MY RULES", 6, false); Btn B(float x, float y, string s, Color c, Action a, float w = .60f) { var q = new Btn(b, new Vector3(x, y, -.014f), w, .13f, s, c, a, .36f); q.can = () => Owner.Is; return q; }
            var g = B(0, .245f, "", UI.Green, () => { bool on = !guests; Owner.Do(Owner.Cmd.Door, 255, on ? 1 : 0); }, 1.24f); g.text = () => { g.Color_(guests ? UI.Green : UI.Red); return guests ? "GUESTS WELCOME: THE DOOR STAYS OPEN" : "NO GUESTS: ONLY YOU CAN OPEN THE DOOR"; }; B(-.32f, .09f, "OPEN MY MENU", UI.Purple, () => Mod.Open()); B(.32f, .09f, "BAN LIST", UI.Red, () => Mod.Open("bans")); B(-.32f, -.065f, "FIREWORKS", UI.Blue, () => Owner.Do(Owner.Cmd.Works)); B(.32f, -.065f, "BANANA RAIN", UI.Gold, () => Owner.Do(Owner.Cmd.Rain));
            UI.Label(b, Inp.mode == Inp.Mode.Desktop ? "Press <color=#FFD36B>Q</color> to open your menu anywhere.\nWith the hammer, left click close to a player to ban them.\nThe game always asks first, so nobody gets banned by accident." : "Press <color=#FFD36B>X</color> on the left controller to open your menu anywhere.\nHold grip with the hammer and hit a player to ban them.\nThe game always asks first, so nobody gets banned by accident.", .44f, new Vector2(0, -.285f), UI.Cream, 1.30f);
        }

        // ---------- typing the secret code
        static string typed = ""; static bool wait;
        public static void Keypad()
        {
            typed = ""; wait = false; var p = UI.Open("THE OWNER CODE", .86f, .66f, null, .64f); var show_ = UI.Label(p, "", .50f, new Vector2(0, .205f), Color.white); var note = UI.Label(p, "", .27f, new Vector2(0, .142f), UI.Cream); const string k = Owner.Abc; Btn ok = null;
            void Fresh_() { string s = ""; for (int i = 0; i < Owner.Len; i++) s += (i > 0 && i % 4 == 0 ? " - " : "") + (i >= typed.Length ? "<color=#8F8778>_</color>" : i < typed.Length - 4 ? "<color=#FFD36B>*</color>" : typed[i].ToString()); show_.text = s; note.text = wait ? "Checking..." : "20 letters and numbers. The owner keeps them in a secret place"; }
            for (int i = 0; i < k.Length; i++) { char c = k[i]; new Btn(p, new Vector3((i % 8 - 3.5f) * .094f, .075f - i / 8 * .082f, -.012f), .086f, .074f, c.ToString(), UI.Grey, () => { if (typed.Length < Owner.Len && !wait) typed += c; Fresh_(); }, .38f); }
            new Btn(p, new Vector3(-.305f, -.275f, -.012f), .20f, .078f, "DELETE", UI.Red, () => { if (typed.Length > 0 && !wait) typed = typed.Substring(0, typed.Length - 1); Fresh_(); }, .28f); ok = new Btn(p, new Vector3(0, -.275f, -.012f), .36f, .078f, "OPEN THE DOOR", UI.Green, () => { wait = true; Fresh_(); Owner.Try(typed, Done); }, .30f) { can = () => typed.Length == Owner.Len && !wait }; new Btn(p, new Vector3(.305f, -.275f, -.012f), .20f, .078f, "CLOSE", UI.Wood, UI.Close, .28f);
            if (Application.platform != RuntimePlatform.Android) new Btn(p, new Vector3(.36f, .285f, -.012f), .11f, .055f, "PASTE", UI.Blue, () => { typed = Owner.Norm(GUIUtility.systemCopyBuffer); Fresh_(); }, .24f); Fresh_();
        }
        static void Done(bool ok)
        {
            wait = false; UI.Close(); if (ok) { Snd.Jingle("j_clear"); Fx.Burst(Fx.T.Star, Rig.I.head + Rig.I.Flat * 1.1f, 26, 2.6f, .28f, 1, gold); UI.Toast("YOU ARE THE OWNER!", "Welcome to your castle", 5, gold); } else { Snd.Ui("deny"); Snd.Play("laugh", Door + Vector3.up * 1.5f, .8f); UI.Toast("NOPE!", "That is not the owner code", 3, new Color(1, .6f, .45f)); }
        }

        /// <summary>The owner hops into the room from anywhere in the castle.</summary>
        public static void Go() { if (!Owner.Is || Run.phase != Phase.Camp || !World.OwnerRoot) return; Wake(true); Owner.Poof(Rig.I.head, gold); Rig.I.Teleport(new Vector3(World.DoorX, 0, 15.7f), 0); HUD.Fade(.25f); Owner.Poof(Rig.I.head, gold); }
        static void Wake(bool on) { var r = World.OwnerRoot; if (!r || r.gameObject.activeSelf == on) return; r.gameObject.SetActive(on); Physics.SyncTransforms(); }
        /// <summary>The hammer hit something in here that is not a player.</summary>
        public static void Bonk(Vector3 at, Vector3 v, float sp) { if (rude != null && World.OwnerRoot && World.OwnerRoot.gameObject.activeSelf) rude.Hit(at, v, sp); }

        // ---------- each frame in the castle
        public static void Tick(float dt)
        {
            if (!root || !door) return; var me = Rig.I.head; bool any = false, inside = false, near = false, way = false; foreach (var p in Player.All) { bool o = p.local ? Owner.Is : p.owner; any |= o; if (o && (p.head - Door).Flat().magnitude < 2.3f) near = true; if (o && Deep(p.head)) inside = true; if (Mathf.Abs(p.head.x - World.DoorX) < 1.1f && Mathf.Abs(p.head.z - Door.z) < .75f) way = true; } if (guests && !any) guests = false;
            open = guests || near || way && lift > .3f; float to = open ? 1 : 0; if (lift != to) { if (open != was) { was = open; Snd.Play(open ? "door_open" : "door_lock", Door + Vector3.up, .9f); if (open) Fx.Burst(Fx.T.Star, Door + new Vector3(0, 1.3f, -.4f), 14, 1.6f, .18f, .8f, gold); } lift = Mathf.MoveTowards(lift, to, dt * 1.25f); door.localPosition = Door + Vector3.up * (2.56f * U.Smooth(0, 1, lift)); Physics.SyncTransforms(); }
            bool deep = Deep(me); Wake(lift > 0 || deep); veil?.Tick(!Owner.Is && !guests && !deep, lift, dt); if (sign) { string s = guests ? "GUESTS WELCOME" : "OWNER ONLY"; if (sign.text != s) sign.text = s; }
            // nobody stays locked in
            if (deep && !Owner.Is && !guests && !inside) { outT += dt; if (outT > 2.5f) { outT = 0; Owner.Poof(me, gold); Rig.I.Teleport(new Vector3(World.DoorX, 0, 12.3f), 180); HUD.Fade(.25f); UI.Toast("BACK TO THE CASTLE", "The golden room is closed now", 3, gold); } } else outT = 0; if (World.OwnerRoot && World.OwnerRoot.gameObject.activeSelf) rude?.Tick(dt);
        }

        /// <summary>A cheeky baboon to practise on. He always comes back.</summary>
        sealed class Rude
        {
            readonly Baboon b; readonly Vector3 home; readonly TextMeshPro talk; Vector3 p, v; float spin, spinV, t, sayAt, hitAt; int n, say; bool fly, away; static readonly string[] lines = { "Your game is boring!", "I am the REAL owner!", "You can't ban me!", "Nah nah nah nah nah!", "I never play fair!", "Bananas are ugly!" }, again = { "I'm back! Ha ha!", "That was nothing!", "Missed me?", "My cousin will ban YOU!", "Ouch... I mean, nice try!" };
            public Rude(Transform r, Vector3 at) { home = p = at; b = new Baboon(r, false); var f = Cosmetics.Furs[6]; b.Look(f.c, f.tint, 0); b.root.rotation = Quaternion.Euler(0, 90, 0); talk = UI.Text(r, "", .75f, new Color(1, .93f, .85f), 1.5f); }
            public void Hit(Vector3 at, Vector3 vel, float sp) { if (fly || away || (U.SegClosest(p + Vector3.up * .75f, p + Vector3.up * .15f, at) - at).sqrMagnitude > .42f * .42f) return; n++; fly = true; t = 0; var d = vel.Flat(); d = d.sqrMagnitude < .1f ? Vector3.right : d.normalized; v = d * Mathf.Clamp(sp * .5f, 1.5f, 4) + Vector3.up * 7.5f; spinV = U.R(500, 900) * (U.P(.5f) ? 1 : -1); BanHammer.Boom(at); Fx.Number(p + Vector3.up * 1.3f, "BANNED!", new Color(1, .35f, .25f), 2.6f); Snd.Play("hurt", p + Vector3.up, .9f, 1.3f); Snd.Ui("cheer", .4f); }
            public void Tick(float dt)
            {
                t += dt; var q = Quaternion.Euler(0, 90, 0); if (fly) { v.y -= 7 * dt; p += v * dt; spin += spinV * dt; p.x = Mathf.Clamp(p.x, World.Rx0 + .4f, World.Rx1 - .4f); p.z = Mathf.Clamp(p.z, World.Rz0 + .4f, World.Rz1 - .4f); if (U.P(dt * 40)) Fx.Emit(Fx.T.Smoke, p + Vector3.up * .5f, UnityEngine.Random.insideUnitSphere * .4f, .25f, .6f, new Color(.7f, .7f, .7f, .5f)); if (p.y > 3.1f || t > 1.5f) { fly = false; away = true; t = 0; Fx.Burst(Fx.T.Star, p + Vector3.up * .5f, 20, 2.6f, .3f, .8f, gold); Snd.Play("poof", p, 1); Snd.Ui("golden", .5f); b.Show(false); talk.text = ""; } }
                else if (away) { if (t < 3.2f) return; away = false; t = 0; p = home; spin = 0; b.Show(true); Owner.Poof(home + Vector3.up * .5f, new Color(.8f, .5f, 1)); Snd.Play("laugh", home, .7f, 1.3f); talk.text = again[n % again.Length]; sayAt = Time.time + 5; }
                else if (Time.time > sayAt) { sayAt = Time.time + 5; talk.text = lines[say++ % lines.Length]; if (U.P(.6f)) Snd.Play("ooh", home, .4f, 1.4f); }
                float br = Mathf.Sin(Time.time * 6), w = Mathf.Sin(Time.time * 11); var look = Rig.I.head - (p + Vector3.up * .7f); float yaw = fly ? spin : U.YawOf(look); q = Quaternion.Euler(0, yaw, 0); var r = fly ? Quaternion.Euler(spin, yaw, 0) : q; var h = p + Vector3.up * (.70f + (fly ? 0 : Mathf.Abs(br) * .05f)); b.Pose(h, r, h + r * new Vector3(-.26f, fly ? .15f : .02f + w * .05f, .16f), r * Quaternion.Euler(-40, 0, 0), h + r * new Vector3(.26f, fly ? .12f : .02f - w * .05f, .16f), r * Quaternion.Euler(-40, 0, 0), Vector4.one * .1f, Vector4.one * .1f, dt); talk.transform.position = p + Vector3.up * 1.22f; var d = talk.transform.position - Rig.I.head; if (d.sqrMagnitude > .01f) talk.transform.rotation = Quaternion.LookRotation(d);
            }
        }
    }
}
