using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>A weapon model shown in a hand.</summary>
    public sealed class WeaponView
    {
        public readonly Transform t; MeshFilter mf; readonly MeshRenderer mr; int pack = -2; bool boss; float show; public Wpn w; readonly Transform root;
        public WeaponView(Transform parent) { root = parent; var g = U.Go("weapon", parent, Shapes.Cube, Res.Char("Items")); t = g.transform; mf = g.GetComponent<MeshFilter>(); mr = g.GetComponent<MeshRenderer>(); g.SetActive(false); }
        public void Set(int p, bool owner = false) { if (p == pack && owner == boss) return; pack = p; boss = owner; w = Wpn.Unpack(p, owner); if (w.D.mesh != null) { mf.sharedMesh = Res.Mesh(w.D.mesh); mr.sharedMaterial = w.D.Mat; } show = 0; }
        public static Quaternion Aim(Quaternion hand, WK k, float side) => k == WK.Shield ? hand * Quaternion.FromToRotation(Vector3.up, Vector3.right * side) : hand * Quaternion.Euler(-Save.D.weaponPitch, 0, 0);
        public static Vector3 At(Vector3 hand, Quaternion rot, WK k, float side) => k == WK.Shield ? hand + rot * new Vector3(side * .06f, 0, .02f) : hand + rot * new Vector3(0, .005f, .0f);
        public void Pose(Vector3 hand, Quaternion rot, float side, bool drawn, float size, float dt)
        {
            show = Mathf.MoveTowards(show, drawn && w.D.mesh != null ? 1 : 0, dt * 9); bool on = show > .01f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return;
            t.SetPositionAndRotation(At(hand, rot, w.k, side), Aim(rot, w.k, side)); t.localScale = Vector3.one * (Mathf.Max(.02f, U.OutBack(show)) * size);
        }
    }

    public sealed class Player
    {
        public static readonly List<Player> All = new List<Player>(); public static Player Me;
        public static Player Get(int id) { foreach (var p in All) if (p.id == id) return p; return null; }
        public int id, fur, hat, level = 1; public string name, uid = ""; public readonly int[] worn = new int[4]; public bool local, down; public float hp = 100, maxHp = 100, invul, iceReady, novaReady, downAt, reviveT, lastSeen, hurtAt = -9, regenAt; public Baboon body;
        /// <summary>Whether this player is the owner of the game: checked by us, and for other guests also confirmed by the host.</summary>
        public bool owner => !local && proven && (sure || Net.IsHost || id == 0); public bool proven, sure, crowned = true, knows, greeted; /// <summary>The moderator room this player looks after, 0 to 4, checked by our own headset. -1 for everybody else.</summary>
        public bool badge = true; public Transform badgeOn; public int badgeKey;
        public int staff = -1; public readonly Staff.Card card = new Staff.Card(); public byte[] ask; public float askAt, iceTill; Transform crown;
        public Vector3 head, vel; public Quaternion headRot = Quaternion.identity; public readonly Vector3[] hand = new Vector3[2]; public readonly Quaternion[] handRot = { Quaternion.identity, Quaternion.identity }; public readonly int[] pack = { 0, 1 }; public readonly bool[] drawn = new bool[2]; readonly float[] grip = new float[2], trig = new float[2];
        struct Pose { public float t; public Vector3 h, a, b; public Quaternion hr, ar, br; } readonly Pose[] past = new Pose[12]; int pasts, lastMs; float stamp, shift, late, gap, delay; public string Lag => "delay " + (delay * 1000).ToString("0") + " ms, uneven " + (late * 1000).ToString("0") + " ms, every " + (gap * 1000).ToString("0") + " ms"; readonly WeaponView[] view = new WeaponView[2]; TMPro.TextMeshPro tag; Transform root; bool got; public Transform shadow;
        public Vector3 Chest => head + Vector3.down * .24f; public Vector3 Feet => local ? Rig.I.Feet : head + Vector3.down * .64f; public bool Alive => !down;

        public static Player Add(int id, bool local)
        {
            var p = new Player { id = id, local = local }; p.root = new GameObject("Player " + id).transform; p.root.SetParent(Main.I.transform, false); p.body = new Baboon(p.root, local) { longer = 1.2f, shrug = .08f }; p.name = "Baboon"; All.Add(p); if (local) Me = p;
            for (int i = 0; i < 2; i++) p.view[i] = new WeaponView(p.root); p.shadow = U.Go("shadow", p.root, Shapes.Disc, Blob).transform;
            if (!local) { p.tag = UI.Text(p.root, "", 1.1f, Color.white); p.body.Show(false); } p.maxHp = p.hp = 100; return p;
        }
        static Material blob; public static Material Blob { get { if (!blob) { blob = new Material(Res.Fx("fx_blob", false)); blob.SetColor(P.Color, new Color(0, 0, 0, .62f)); } return blob; } }
        public static void Remove(int id) { var p = Get(id); if (p == null) return; All.Remove(p); p.body.Destroy(); Object.Destroy(p.root.gameObject); if (Me == p) Me = null; }
        public void SetInfo(string n, int fur, int hat) { name = string.IsNullOrEmpty(n) ? "Baboon " + (id + 1) : n; this.fur = Mathf.Clamp(fur, 0, Cosmetics.Furs.Length - 1); this.hat = Mathf.Clamp(hat, 0, Cosmetics.Hats.Length - 1); Dress(); if (tag) tag.text = name; }
        /// <summary>Shows fur, hat and armor on the body.</summary>
        public void Dress() { if (local) { for (int i = 0; i < 4; i++) worn[i] = Save.D.worn[i]; level = Save.D.level; uid = Save.D.uid; } var f = Cosmetics.Furs[fur]; body.Look(f.c, f.tint, worn[0] != 0 ? 0 : hat); body.Wear(worn); }
        /// <summary>Name, looks, armor and level in one go, for the others.</summary>
        public static Buf WriteLook(Buf b, string name, int fur, int hat, int level, string uid, int[] worn) { b.T(name).B(fur).B(hat).B(Mathf.Min(255, level)).T(uid); for (int i = 0; i < 4; i++) b.I(worn[i]); return b; }
        public Buf WriteLook(Buf b) => WriteLook(b, name, fur, hat, level, uid, worn);
        public static void SkipLook(Buf b) { b.T(); b.B(); b.B(); b.B(); b.T(); for (int i = 0; i < 4; i++) b.I(); }
        public void ReadLook(Buf b) { string n = b.T(); int f = b.B(), h = b.B(); level = Mathf.Max(1, b.B()); uid = b.T(); for (int i = 0; i < 4; i++) worn[i] = b.I(); SetInfo(Social.Clean(n), f, h); }
        public void SendInfo() { if (local) Dress(); Net.Others(WriteLook(Net.Begin(Ev.Info).B(id))); }

        // ---------- each frame
        public void Tick(float dt)
        {
            if (local)
            {
                var r = Rig.I; head = r.head; headRot = r.headRot; vel = r.vel; for (int i = 0; i < 2; i++) { hand[i] = r.hands[i].pos; handRot[i] = r.hands[i].rot; grip[i] = r.hands[i].gripV; trig[i] = r.hands[i].trigV; pack[i] = BB.Me.wpn[i].Pack; drawn[i] = Arms.I.arm[i].Drawn; }
                maxHp = BB.Me.MaxHp; if (hp > maxHp) hp = maxHp; if (Net.Online && Net.Beat && Moved()) Net.Others(WritePose(Net.Begin(Ev.Pose)), false);
            }
            else
            {
                if (!got) return; var o = head; Replay(); if (dt > 0) vel = Vector3.Lerp(vel, (head - o) / dt, .2f);
            }
        }
        public void Late(float dt)
        {
            if (!local && !got) return; bool vis = !(local && (Tests.hideMe || Inp.away)); body.Show(vis); if (!vis) { if (local) CameraDouble.Hide(); foreach (var v in view) if (v.t.gameObject.activeSelf) v.t.gameObject.SetActive(false); shadow.gameObject.SetActive(false); return; } Vector4 F(int i) => new Vector4(Mathf.Max(grip[i], drawn[i] ? 1 : 0) * .9f, Mathf.Max(trig[i], drawn[i] ? .8f : grip[i] * .85f), Mathf.Max(grip[i], drawn[i] ? 1 : 0), 0);
            body.Pose(head, down && !local ? headRot * Quaternion.Euler(0, 0, 60) : headRot, hand[0], handRot[0], hand[1], handRot[1], F(0), F(1), dt); if (local) CameraDouble.Pose(this, F(0), F(1), dt); Badge.Tick(this); float size = local ? Arms.Size : 1; for (int i = 0; i < 2; i++) { view[i].Set(pack[i], local ? Owner.Is : owner); view[i].Pose(hand[i], handRot[i], i == 0 ? -1 : 1, drawn[i] && !down, size, dt); }
            float gy = World.GroundY(head); float h = head.y - gy; shadow.position = new Vector3(head.x, gy + .03f, head.z) - Flat(headRot) * .06f; float sz = .62f + h * .12f; shadow.localScale = new Vector3(sz, 1, sz); shadow.gameObject.SetActive(h < 5 && gy > -1);
            if (tag) { tag.transform.position = head + Vector3.up * .42f; var d = tag.transform.position - Rig.I.head; if (d.sqrMagnitude > .01f) tag.transform.rotation = Quaternion.LookRotation(d); tag.color = down ? new Color(1, .3f, .25f) : hp < maxHp * .35f ? new Color(1, .7f, .3f) : Color.white; tag.text = down ? name + "\n<size=70%>DOWN! Touch to help" : owner && crowned ? "<color=#FFCB3D>" + name + "</color>\n<size=72%><color=#FF7A4A>THE OWNER</color>" : staff >= 0 && badge ? name + "\n<size=72%><color=#9FD4FF>MODERATOR</color>" : name + "\n<size=60%><color=#FFD98A>Level " + level + "  " + Hero.Title(level); }
            if (local) return; bool king = owner && crowned; if (king && !crown) { crown = U.Go("owner crown", root, Res.Mesh("h_crown"), Res.Char("Items")).transform; crown.localScale = Vector3.one * 1.7f; } if (!crown) return; if (crown.gameObject.activeSelf != king) crown.gameObject.SetActive(king); if (!king) return; crown.SetPositionAndRotation(head + Vector3.up * (.66f + .02f * Mathf.Sin(Time.time * 2.2f)), Quaternion.Euler(0, Time.time * 70, 0)); if (dt > 0 && U.P(dt * 5)) Fx.Emit(Fx.T.Star, crown.position + Random.insideUnitSphere * .16f, Vector3.up * .25f, .10f, .6f, new Color(1, .85f, .35f));
        }
        static Vector3 Flat(Quaternion q) => (q * Vector3.forward).Flat().normalized;
        Pose told; int toldMix; float toldAt;
        /// <summary>Over the internet, somebody who sits still says so only twice a second.</summary>
        bool Moved()
        {
            float t = Time.unscaledTime; int mix = ((pack[0] * 31 + pack[1]) * 31 + (int)hp) * 8 + (drawn[0] ? 1 : 0) + (drawn[1] ? 2 : 0) + (down ? 4 : 0); if (Net.Wide && !Tests.glide && t - toldAt < .45f && mix == toldMix && (told.h - head).sqrMagnitude < .0001f && (told.a - hand[0]).sqrMagnitude < .0002f && (told.b - hand[1]).sqrMagnitude < .0002f && Quaternion.Angle(told.hr, headRot) < 2 && Quaternion.Angle(told.ar, handRot[0]) < 4 && Quaternion.Angle(told.br, handRot[1]) < 4) return false;
            toldMix = mix; toldAt = t; told = new Pose { h = head, a = hand[0], b = hand[1], hr = headRot, ar = handRot[0], br = handRot[1] }; return true;
        }
        public Buf WritePose(Buf b)
        {
            var h = Tests.Glide(head); b.S((int)(Time.unscaledTimeAsDouble * 1000 % 65536)).V(h).Turn(headRot); for (int i = 0; i < 2; i++) { int w = pack[i] & 0x7FFFF | (drawn[i] ? 1 << 23 : 0) | (down ? 1 << 22 : 0); b.Near(hand[i] - head).Turn(handRot[i]).B(Mathf.RoundToInt(Mathf.Clamp01(grip[i]) * 15) | Mathf.RoundToInt(Mathf.Clamp01(trig[i]) * 15) << 4).S(w).B(w >> 16); } return b.S((int)hp).S((int)maxHp);
        }
        public void ReadPose(Buf b)
        {
            float now = Time.unscaledTime; lastSeen = now; int ms = b.S() & 0xFFFF, d = (short)(ushort)(ms - lastMs); if (got && d <= 0 && d > -3000) return; var p = new Pose { h = b.V(), hr = b.Turn() }; p.a = p.b = p.h;
            for (int i = 0; i < 2; i++) { var at = p.h + b.Near(); var q = b.Turn(); if (i == 0) { p.a = at; p.ar = q; } else { p.b = at; p.br = q; } int g = b.B(); grip[i] = (g & 15) / 15f; trig[i] = (g >> 4) / 15f; int w = b.S() & 0xFFFF; w |= b.B() << 16; pack[i] = w & 0x7FFFF; drawn[i] = (w & 1 << 23) != 0; down = (w & 1 << 22) != 0; } hp = b.S(); maxHp = b.S(); lastMs = ms;
            if (!got || d <= 0 || d > 2500) { got = true; pasts = 0; stamp = 0; shift = now; gap = 1 / 15f; late = .02f; delay = .08f; }
            else { stamp += d / 1000f; if (d < 220) gap = Mathf.Lerp(gap, d / 1000f, .1f); float off = now - stamp; shift = off < shift ? off : Mathf.Min(off, shift + d * .00002f); float l = off - shift; late = l > late ? Mathf.Lerp(late, l, .5f) : Mathf.Max(l, late * (1 - Mathf.Min(d, 300) * .0003f)); }
            p.t = stamp; if (pasts == past.Length) { System.Array.Copy(past, 1, past, 0, pasts - 1); pasts--; } past[pasts++] = p;
        }
        /// <summary>
        /// Messages do not arrive evenly. So we show the others a tiny moment late, exactly between two messages, and they move
        /// smoothly. How late depends on how unevenly the messages come: about a tenth of a second over the internet.
        /// </summary>
        void Replay()
        {
            if (pasts == 0) return; float now = Time.unscaledTime; delay = Mathf.MoveTowards(delay, Mathf.Clamp(gap + late + .006f, .03f, .4f), Time.unscaledDeltaTime * .12f); float t = now - shift - delay; int i = pasts - 1; while (i > 0 && past[i].t > t) i--;
            var a = past[i]; var b = i + 1 < pasts ? past[i + 1] : a; float k = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 0; if (i == pasts - 1 && i > 0 && t > a.t && (a.h - past[i - 1].h).sqrMagnitude < 1) { b = a; a = past[i - 1]; k = b.t > a.t ? 1 + Mathf.Min(t - b.t, .05f) / (b.t - a.t) : 1; } if ((b.h - a.h).sqrMagnitude > 9) k = k < 1 ? 0 : 1;
            head = Between(i, a.h, b.h, k, 0); headRot = Quaternion.SlerpUnclamped(a.hr, b.hr, k); hand[0] = Between(i, a.a, b.a, k, 1); hand[1] = Between(i, a.b, b.b, k, 2); handRot[0] = Quaternion.SlerpUnclamped(a.ar, b.ar, k); handRot[1] = Quaternion.SlerpUnclamped(a.br, b.br, k);
        }

        static Vector3 Of(in Pose p, int w) => w == 0 ? p.h : w == 1 ? p.a : p.b;
        /// <summary>A swing is a curve and not a line of straight pieces, so the neighbours decide in which direction it passes each point.</summary>
        Vector3 Between(int i, Vector3 a, Vector3 b, float k, int w)
        {
            if (k <= 0 || k >= 1 || i + 1 >= pasts) return Vector3.LerpUnclamped(a, b, k); float d = past[i + 1].t - past[i].t; if (d > .25f || d <= 0) return Vector3.Lerp(a, b, k); var line = (b - a) / d;
            Vector3 Way(int n) { if (n < 1 || n + 1 >= pasts) return line; float q = past[n + 1].t - past[n - 1].t; if (q > .5f || q <= 0) return line; var v = (Of(past[n + 1], w) - Of(past[n - 1], w)) / q; return v.sqrMagnitude > 900 ? line : v; }
            float k2 = k * k, k3 = k2 * k; return a * (2 * k3 - 3 * k2 + 1) + Way(i) * ((k3 - 2 * k2 + k) * d) + b * (3 * k2 - 2 * k3) + Way(i + 1) * ((k3 - k2) * d);
        }

        // ---------- health (only the owner decides about its own health)
        public void Heal(float a, bool show = true) { if (!local || down || a <= 0) return; a *= Curse.Heal; float o = hp; hp = Mathf.Min(maxHp, hp + a); if (show && hp - o >= 1) { Fx.Number(head + Rig.I.Flat * .7f + Vector3.down * .15f, "+" + Mathf.RoundToInt(hp - o), new Color(.5f, 1, .45f), 1); HUD.Pulse(new Color(.3f, 1, .35f), .35f); } }
        /// <summary>True when a drawn shield is between you and the danger.</summary>
        public bool Blocks(Vector3 from, Vector3 at)
        {
            for (int i = 0; i < 2; i++) { var a = Arms.I.arm[i]; if (!a.Drawn || a.W.k != WK.Shield) continue; var n = handRot[i] * Vector3.right * (i == 0 ? -1 : 1); var c = hand[i] + n * .06f; var d = from - c; if (Vector3.Dot(d.normalized, n) < .25f) continue; float t = Vector3.Dot(c - at, n) / Mathf.Max(.01f, Vector3.Dot(from - at, n)); if (t < -.1f || t > 1) continue; if (Vector3.Distance(Vector3.Lerp(at, from, Mathf.Clamp01(t)), c) < .46f) { Blocked(i, c, n); return true; } }
            return false;
        }
        void Blocked(int i, Vector3 c, Vector3 n) { Snd.Play("parry", c, .8f, .85f); Fx.Hit(c + n * .05f, n, new Color(1, .85f, .4f), .7f); Inp.Buzz(i, .9f, .1f); Rig.I.Launch(-n.Flat() * 1.6f + Vector3.up * .6f, true); invul = Time.time + .25f; Arms.I.arm[i].Charge(.12f); }
        public bool Hurt(float dmg, Vector3 from, float push = 2.4f, Enemy src = null, bool pierce = false)
        {
            if (!local || down || Run.phase == Phase.Camp && !Run.sparring || Time.time < invul || Main.cheatGod || Owner.God) return false; if (!pierce && Blocks(from, Chest)) return false;
            int ice = BB.Me.L(Bn.IceArmor); if (ice > 0 && Time.time > iceReady) { iceReady = Time.time + 13 - 2 * ice; invul = Time.time + .6f; Fx.Ball(Chest, .8f, new Color(.4f, .8f, 1), .4f); Snd.Play("ice_hit", head, .8f); HUD.Pulse(new Color(.4f, .8f, 1), .5f); Inp.Buzz(0, .5f, .08f); Inp.Buzz(1, .5f, .08f); return false; }
            dmg *= Curse.Dmg * (1 - .1f * BB.Me.L(Bn.ThickSkull)) * (1 - .01f * Wear.S(Gs.Armor)) * (Save.D.easy ? .5f : 1); dmg = Mathf.Max(1, dmg); hp -= dmg; invul = Time.time + .55f; hurtAt = Time.time; Run.stat.taken += dmg; Snd.Play("hurt", head, .8f); HUD.Hurt(from, dmg / maxHp); Inp.Buzz(0, .8f, .12f); Inp.Buzz(1, .8f, .12f);
            if (push > 0 && !Rig.I.frozen) Rig.I.Launch((head - from).Flat().normalized * push + Vector3.up * push * .35f, true);
            int ht = BB.Me.L(Bn.HotTemper); if (ht > 0) BB.Me.hotUntil = Time.time + 5; int fn = BB.Me.L(Bn.FrostNova); if (fn > 0 && Time.time > novaReady) { novaReady = Time.time + 8; float r = 2.5f + fn * .5f; Fx.Shock(Feet, r, new Color(.5f, .9f, 1)); Snd.Play("ice_hit", head); foreach (var e in Enemy.Near(Feet, r)) e.SendHit(new HitInfo { dmg = 4, chill = 1.2f, dir = (e.pos - Feet).normalized, knock = 1.5f }); }
            int sf = BB.Me.L(Bn.StaticFur); if (sf > 0 && src != null && !src.dead) { Fx.Bolt(Chest, src.Center, new Color(.8f, .7f, 1)); Snd.Play("zap", src.Center); src.SendHit(new HitInfo { dmg = 2 + 10 * sf + 10, dir = (src.pos - head).normalized, knock = 1, stun = .4f }); }
            Arms.I.combo = 0; if (hp <= 0) KnockOut(); return true;
        }
        void KnockOut()
        {
            hp = 0; bool lives = !Curse.OneLife && (BB.Me.livesUsed < BB.Me.L(Bn.NineLives) || BB.Me.secondWind > 0) || Run.sparring;
            if (lives)
            {
                if (!Run.sparring) { if (BB.Me.livesUsed < BB.Me.L(Bn.NineLives)) BB.Me.livesUsed++; else BB.Me.secondWind--; } hp = maxHp * .5f; invul = Time.time + 2.5f; Snd.Play("revive", head); Fx.Shock(Feet, 4, new Color(1, .9f, .4f), .6f, 1.2f); HUD.Pulse(new Color(1, .9f, .4f), 1); UI.Toast("NOT TODAY!", "You got back up", 3, new Color(1, .9f, .4f)); foreach (var e in Enemy.Near(Feet, 4)) e.SendHit(new HitInfo { dmg = 5, stun = 1.5f, dir = (e.pos - Feet).normalized, knock = 5 }); return;
            }
            down = true; downAt = Time.time; Save.D.deaths++; Snd.Play("death", head); Net.All(Net.Begin(Ev.Down).B(id)); if (Net.Online && AnyUp()) UI.Toast("YOU ARE DOWN", "A friend can touch you to help you up", 5, new Color(1, .4f, .3f));
        }
        public static bool AnyUp() { foreach (var p in All) if (!p.down) return true; return false; }
        public void GetUp(float frac) { down = false; reviveT = 0; if (local) { hp = Mathf.Max(hp, maxHp * frac); invul = Time.time + 2; Snd.Play("revive", head); HUD.Pulse(new Color(1, .9f, .4f), .8f); } }
        /// <summary>Hold a hand on a friend who is down to lift them back up.</summary>
        public static void TickRevive(float dt)
        {
            if (Me == null || Me.down) return; foreach (var p in All) { if (p == Me || !p.down) { p.reviveT = 0; continue; } bool touch = false; for (int i = 0; i < 2; i++) if (Vector3.Distance(Me.hand[i], p.Chest) < .55f) { touch = true; Inp.Buzz(i, .25f, .03f); } if (!touch) { p.reviveT = Mathf.Max(0, p.reviveT - dt); continue; } p.reviveT += dt; if (U.P(dt * 12)) Fx.Emit(Fx.T.Glow, p.Chest + Random.insideUnitSphere * .4f, Vector3.up, .12f, .6f, new Color(1, .9f, .4f)); if (p.reviveT > 1.8f) { p.reviveT = 0; Save.D.revives++; Net.All(Net.Begin(Ev.Up).B(p.id).F(.45f)); } }
        }
    }
}
